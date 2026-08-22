#!/usr/bin/env python3
"""Local HTTP server for the manual video cut annotator."""

from __future__ import annotations

import json
import mimetypes
import os
import re
import sys
import threading
import webbrowser
from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer
from pathlib import Path
from urllib.parse import parse_qs, unquote, urlparse

HERE = Path(__file__).resolve().parent
TOOLS_DIR = HERE.parent
PROJECT_ROOT = HERE.parents[3] if len(HERE.parents) >= 4 else Path.cwd()

if str(TOOLS_DIR) not in sys.path:
    sys.path.insert(0, str(TOOLS_DIR))
if str(HERE) not in sys.path:
    sys.path.insert(0, str(HERE))

from media_bin import ensure_media_path  # noqa: E402

ensure_media_path()

from cut_from_markers import default_project_paths, export_annotation  # noqa: E402
from split_drone_videos import make_source_id, probe_duration  # noqa: E402

DEFAULT_PORT = 8765


def resolve_paths(project_root: Path) -> dict[str, Path]:
    paths = default_project_paths(project_root)
    paths["annotation_dir"].mkdir(parents=True, exist_ok=True)
    return paths


def annotation_path_for(paths: dict[str, Path], source_file: str) -> Path:
    safe = re.sub(r"[^\w\u4e00-\u9fff.-]+", "_", source_file)
    if safe.lower().endswith(".mp4"):
        safe = safe[:-4]
    return paths["annotation_dir"] / f"{safe}.json"


class ManualCutHandler(BaseHTTPRequestHandler):
    server_version = "ManualCutServer/1.2"

    def log_message(self, fmt: str, *args) -> None:
        msg = fmt % args
        # Skip noisy video range requests in logs.
        if " /media/" in msg and " 206 " in msg:
            return
        sys.stderr.write("%s - %s\n" % (self.address_string(), msg))

    def handle_error(self, request, client_address) -> None:
        exc = sys.exc_info()[1]
        if isinstance(exc, (BrokenPipeError, ConnectionResetError)):
            return
        super().handle_error(request, client_address)

    def _safe_write(self, data: bytes) -> bool:
        try:
            self.wfile.write(data)
            return True
        except (BrokenPipeError, ConnectionResetError):
            return False

    @property
    def paths(self) -> dict[str, Path]:
        return self.server.paths  # type: ignore[attr-defined]

    def _send_json(self, code: int, payload: dict | list) -> None:
        body = json.dumps(payload, ensure_ascii=False).encode("utf-8")
        self.send_response(code)
        self.send_header("Content-Type", "application/json; charset=utf-8")
        self.send_header("Content-Length", str(len(body)))
        self.send_header("Access-Control-Allow-Origin", "*")
        self.end_headers()
        self.wfile.write(body)

    def _read_json_body(self) -> dict:
        length = int(self.headers.get("Content-Length", "0"))
        raw = self.rfile.read(length) if length > 0 else b"{}"
        return json.loads(raw.decode("utf-8") or "{}")

    def do_OPTIONS(self) -> None:
        self.send_response(204)
        self.send_header("Access-Control-Allow-Origin", "*")
        self.send_header("Access-Control-Allow-Methods", "GET, POST, OPTIONS")
        self.send_header("Access-Control-Allow-Headers", "Content-Type")
        self.end_headers()

    def do_GET(self) -> None:
        parsed = urlparse(self.path)
        route = parsed.path

        if route in ("/", "/index.html"):
            return self._serve_file(HERE / "annotator.html", "text/html; charset=utf-8")

        if route == "/api/sources":
            return self._api_sources()

        if route == "/api/config":
            return self._send_json(200, {
                "output_dir": str(self.paths["output_dir"]),
                "naming": "game",
                "version": 3,
            })

        if route == "/api/annotation":
            qs = parse_qs(parsed.query)
            source_file = qs.get("file", [""])[0]
            if not source_file:
                return self._send_json(400, {"error": "missing file query"})
            return self._api_get_annotation(unquote(source_file))

        if route.startswith("/media/"):
            filename = unquote(route[len("/media/"):])
            video_path = self.paths["source_dir"] / filename
            if not video_path.is_file():
                self.send_error(404, "video not found")
                return
            return self._serve_video(video_path)

        self.send_error(404)

    def do_POST(self) -> None:
        parsed = urlparse(self.path)
        route = parsed.path

        if route == "/api/annotation":
            return self._api_save_annotation()

        if route == "/api/export":
            return self._api_export()

        self.send_error(404)

    def _api_sources(self) -> None:
        source_dir = self.paths["source_dir"]
        files = sorted(source_dir.glob("*.mp4")) if source_dir.is_dir() else []
        items = []
        for path in files:
            ann = annotation_path_for(self.paths, path.name)
            segment_count = 0
            if ann.is_file():
                try:
                    data = json.loads(ann.read_text(encoding="utf-8"))
                    segment_count = len(data.get("segments") or [])
                except json.JSONDecodeError:
                    segment_count = 0
            try:
                duration = probe_duration(path)
            except Exception:
                duration = 0.0
            items.append({
                "file": path.name,
                "source_id": make_source_id(path),
                "duration": duration,
                "annotated_segments": segment_count,
                "has_annotation": ann.is_file(),
            })
        self._send_json(200, {"sources": items, "source_dir": str(source_dir)})

    def _api_get_annotation(self, source_file: str) -> None:
        ann_path = annotation_path_for(self.paths, source_file)
        video_path = self.paths["source_dir"] / source_file
        if ann_path.is_file():
            data = json.loads(ann_path.read_text(encoding="utf-8"))
        else:
            data = {
                "source_file": source_file,
                "source_id": make_source_id(video_path) if video_path.is_file() else "",
                "segments": [],
            }
        self._send_json(200, data)

    def _api_save_annotation(self) -> None:
        data = self._read_json_body()
        source_file = data.get("source_file")
        if not source_file:
            return self._send_json(400, {"error": "source_file required"})
        video_path = self.paths["source_dir"] / source_file
        if not video_path.is_file():
            return self._send_json(404, {"error": f"video not found: {source_file}"})
        if not data.get("source_id"):
            data["source_id"] = make_source_id(video_path)
        ann_path = annotation_path_for(self.paths, source_file)
        ann_path.write_text(json.dumps(data, ensure_ascii=False, indent=2), encoding="utf-8")
        self._send_json(200, {"ok": True, "path": str(ann_path), "segments": len(data.get("segments") or [])})

    def _api_export(self) -> None:
        data = self._read_json_body()
        source_file = data.get("source_file")
        dry_run = bool(data.get("dry_run"))
        if not source_file:
            return self._send_json(400, {"error": "source_file required"})
        ann_path = annotation_path_for(self.paths, source_file)
        if not ann_path.is_file():
            return self._send_json(404, {"error": "annotation not saved yet"})
        try:
            result = export_annotation(
                ann_path,
                self.paths["source_dir"],
                self.paths["output_dir"],
                self.paths["manifest"],
                dry_run=dry_run,
            )
            self._send_json(200, {"ok": True, **result})
        except Exception as exc:  # noqa: BLE001
            self._send_json(500, {"error": str(exc)})

    def _serve_file(self, path: Path, content_type: str) -> None:
        body = path.read_bytes()
        self.send_response(200)
        self.send_header("Content-Type", content_type)
        self.send_header("Content-Length", str(len(body)))
        self.end_headers()
        self.wfile.write(body)

    def _serve_video(self, path: Path) -> None:
        file_size = path.stat().st_size
        range_header = self.headers.get("Range")
        content_type = mimetypes.guess_type(str(path))[0] or "video/mp4"

        if range_header:
            match = re.match(r"bytes=(\d+)-(\d*)", range_header)
            if not match:
                self.send_error(400)
                return
            start = int(match.group(1))
            end = int(match.group(2)) if match.group(2) else file_size - 1
            end = min(end, file_size - 1)
            length = end - start + 1
            self.send_response(206)
            self.send_header("Content-Type", content_type)
            self.send_header("Accept-Ranges", "bytes")
            self.send_header("Content-Range", f"bytes {start}-{end}/{file_size}")
            self.send_header("Content-Length", str(length))
            self.end_headers()
            with path.open("rb") as f:
                f.seek(start)
                if not self._safe_write(f.read(length)):
                    return
            return

        self.send_response(200)
        self.send_header("Content-Type", content_type)
        self.send_header("Accept-Ranges", "bytes")
        self.send_header("Content-Length", str(file_size))
        self.end_headers()
        with path.open("rb") as f:
            while chunk := f.read(1024 * 1024):
                if not self._safe_write(chunk):
                    return


class ManualCutServer(ThreadingHTTPServer):
    allow_reuse_address = True

    def __init__(self, server_address, RequestHandlerClass, paths: dict[str, Path]):
        super().__init__(server_address, RequestHandlerClass)
        self.paths = paths


def main() -> int:
    import argparse

    parser = argparse.ArgumentParser()
    parser.add_argument("--project-root", default=str(PROJECT_ROOT))
    parser.add_argument("--port", type=int, default=DEFAULT_PORT)
    parser.add_argument("--no-browser", action="store_true")
    args = parser.parse_args()

    project_root = Path(args.project_root).expanduser().resolve()
    paths = resolve_paths(project_root)

    server = ManualCutServer(("127.0.0.1", args.port), ManualCutHandler, paths)
    url = f"http://127.0.0.1:{args.port}/"
    print(f"Manual cut annotator: {url}")
    print(f"Source: {paths['source_dir']}")
    print(f"Annotations: {paths['annotation_dir']}")
    print(f"Export -> {paths['output_dir']}")
    print("Press Ctrl+C to stop.")

    if not args.no_browser:
        threading.Timer(0.4, lambda: webbrowser.open(url)).start()

    try:
        server.serve_forever()
    except KeyboardInterrupt:
        print("\nStopped.")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
