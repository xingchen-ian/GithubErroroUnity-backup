using GameStructureSO.Game.Escape.Controllers;
using UnityEditor;
using UnityEngine;

namespace GameStructureSO.Game.Escape.Editor
{
    public static class EscapeRagdollCreator
    {
        private const string MenuPath = "Game Structure SO/Escape/Create Simple Ragdoll For Selected Soldier";

        [MenuItem(MenuPath, true)]
        private static bool CanCreate()
        {
            return Selection.activeGameObject != null
                && Selection.activeGameObject.GetComponentInParent<SoldierController>() != null;
        }

        [MenuItem(MenuPath, false, 80)]
        private static void Create()
        {
            SoldierController soldier = Selection.activeGameObject.GetComponentInParent<SoldierController>();
            if (soldier == null)
            {
                EditorUtility.DisplayDialog("Create Simple Ragdoll", "Select the soldier object or one of its children first.", "OK");
                return;
            }

            Animator animator = soldier.GetComponentInChildren<Animator>();
            if (animator == null || !animator.isHuman)
            {
                EditorUtility.DisplayDialog(
                    "Create Simple Ragdoll",
                    "The selected soldier needs a Humanoid Animator. If the model is Generic, configure ragdoll bones manually.",
                    "OK");
                return;
            }

            Undo.SetCurrentGroupName("Create Simple Soldier Ragdoll");
            int group = Undo.GetCurrentGroup();

            Rigidbody hips = EnsurePart(animator.GetBoneTransform(HumanBodyBones.Hips), 12f, 0.18f, 0.35f, null);
            Rigidbody spine = EnsurePart(animator.GetBoneTransform(HumanBodyBones.Spine), 8f, 0.16f, 0.32f, hips);
            Rigidbody chest = EnsurePart(GetFirstBone(animator, HumanBodyBones.Chest, HumanBodyBones.UpperChest), 8f, 0.17f, 0.34f, spine != null ? spine : hips);
            Rigidbody head = EnsurePart(animator.GetBoneTransform(HumanBodyBones.Head), 4f, 0.12f, 0.22f, chest != null ? chest : spine);

            Rigidbody leftUpperLeg = EnsurePart(animator.GetBoneTransform(HumanBodyBones.LeftUpperLeg), 7f, 0.11f, 0.38f, hips);
            Rigidbody leftLowerLeg = EnsurePart(animator.GetBoneTransform(HumanBodyBones.LeftLowerLeg), 5f, 0.09f, 0.36f, leftUpperLeg);
            EnsurePart(animator.GetBoneTransform(HumanBodyBones.LeftFoot), 2f, 0.08f, 0.18f, leftLowerLeg);

            Rigidbody rightUpperLeg = EnsurePart(animator.GetBoneTransform(HumanBodyBones.RightUpperLeg), 7f, 0.11f, 0.38f, hips);
            Rigidbody rightLowerLeg = EnsurePart(animator.GetBoneTransform(HumanBodyBones.RightLowerLeg), 5f, 0.09f, 0.36f, rightUpperLeg);
            EnsurePart(animator.GetBoneTransform(HumanBodyBones.RightFoot), 2f, 0.08f, 0.18f, rightLowerLeg);

            Rigidbody leftUpperArm = EnsurePart(animator.GetBoneTransform(HumanBodyBones.LeftUpperArm), 3f, 0.08f, 0.28f, chest != null ? chest : spine);
            Rigidbody leftLowerArm = EnsurePart(animator.GetBoneTransform(HumanBodyBones.LeftLowerArm), 2f, 0.07f, 0.25f, leftUpperArm);
            EnsurePart(animator.GetBoneTransform(HumanBodyBones.LeftHand), 1f, 0.055f, 0.12f, leftLowerArm);

            Rigidbody rightUpperArm = EnsurePart(animator.GetBoneTransform(HumanBodyBones.RightUpperArm), 3f, 0.08f, 0.28f, chest != null ? chest : spine);
            Rigidbody rightLowerArm = EnsurePart(animator.GetBoneTransform(HumanBodyBones.RightLowerArm), 2f, 0.07f, 0.25f, rightUpperArm);
            EnsurePart(animator.GetBoneTransform(HumanBodyBones.RightHand), 1f, 0.055f, 0.12f, rightLowerArm);

            if (soldier.GetComponent<SoldierDeathDynamics>() == null)
                Undo.AddComponent<SoldierDeathDynamics>(soldier.gameObject);

            EditorUtility.SetDirty(soldier.gameObject);
            Undo.CollapseUndoOperations(group);

            EditorUtility.DisplayDialog(
                "Create Simple Ragdoll",
                "Simple ragdoll parts were created. Enter Play Mode and kill the soldier to test the death dynamics.",
                "OK");
        }

        private static Transform GetFirstBone(Animator animator, HumanBodyBones first, HumanBodyBones second)
        {
            Transform bone = animator.GetBoneTransform(first);
            return bone != null ? bone : animator.GetBoneTransform(second);
        }

        private static Rigidbody EnsurePart(Transform bone, float mass, float radius, float height, Rigidbody connectedBody)
        {
            if (bone == null) return null;

            Rigidbody body = bone.GetComponent<Rigidbody>();
            if (body == null)
                body = Undo.AddComponent<Rigidbody>(bone.gameObject);
            else
                Undo.RecordObject(body, "Configure Ragdoll Rigidbody");

            body.mass = mass;
            body.isKinematic = true;
            body.useGravity = false;
            body.collisionDetectionMode = CollisionDetectionMode.Discrete;

            CapsuleCollider collider = bone.GetComponent<CapsuleCollider>();
            if (collider == null)
                collider = Undo.AddComponent<CapsuleCollider>(bone.gameObject);
            else
                Undo.RecordObject(collider, "Configure Ragdoll Collider");

            collider.radius = radius;
            collider.height = Mathf.Max(height, radius * 2f);
            collider.direction = GuessCapsuleDirection(bone);
            collider.center = Vector3.zero;
            collider.isTrigger = false;
            collider.enabled = false;

            if (connectedBody != null)
            {
                CharacterJoint joint = bone.GetComponent<CharacterJoint>();
                if (joint == null)
                    joint = Undo.AddComponent<CharacterJoint>(bone.gameObject);
                else
                    Undo.RecordObject(joint, "Configure Ragdoll Joint");

                joint.connectedBody = connectedBody;
                joint.enablePreprocessing = false;
                joint.swing1Limit = SoftLimit(35f);
                joint.swing2Limit = SoftLimit(25f);
                joint.lowTwistLimit = SoftLimit(-25f);
                joint.highTwistLimit = SoftLimit(25f);
            }

            EditorUtility.SetDirty(bone.gameObject);
            return body;
        }

        private static int GuessCapsuleDirection(Transform bone)
        {
            string name = bone.name.ToLowerInvariant();
            if (name.Contains("arm") || name.Contains("hand")) return 0;
            if (name.Contains("leg") || name.Contains("foot")) return 1;
            return 1;
        }

        private static SoftJointLimit SoftLimit(float limit)
        {
            SoftJointLimit result = new SoftJointLimit();
            result.limit = limit;
            return result;
        }
    }
}
