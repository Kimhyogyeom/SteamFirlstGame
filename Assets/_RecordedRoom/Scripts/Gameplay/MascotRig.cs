using System;
using System.Collections.Generic;
using UnityEngine;

namespace RecordedRoom.Gameplay
{
    /// <summary>
    /// 통짜로 빚은 뭉이의 팔다리·몸통에 실행할 때 관절을 심는다 (팔꿈치·손목·무릎·발목·허리).
    /// 관절 위치는 MascotSculptor의 모양과 짝이다. 복제(Instantiate)해도 그대로 이어지도록 전부 직렬화한다.
    /// </summary>
    [Serializable]
    public class MascotRig
    {
        // MascotSculptor.Arm / Leg의 마디 위치
        public static readonly Vector3 Elbow = new Vector3(0f, -0.58f, -0.02f), Wrist = new Vector3(0f, -1.14f, 0.05f);
        public static readonly Vector3 Knee = new Vector3(0f, -0.48f, 0.03f), Ankle = new Vector3(0f, -0.92f, 0f);
        static readonly Vector3 Pelvis = new Vector3(0f, 1f, 0f), Waist = new Vector3(0f, 1.16f, 0f);

        public bool Ready;
        public Transform Hips, Chest, Head;
        /// <summary>0 왼쪽, 1 오른쪽.</summary>
        public Transform[] Shoulder, Forearm, Hand, Thigh, Shin, Foot;

        static readonly Dictionary<Mesh, Mesh> skinned = new Dictionary<Mesh, Mesh>();

        public void Build(Transform body, Transform head, Transform leftArm, Transform rightArm, Transform leftLeg, Transform rightLeg)
        {
            var torso = body.Find("Torso");
            Hips = Bone("Hips", body, Pelvis);
            Chest = Bone("Chest", Hips, Waist - Pelvis);
            Skin(torso, new[] { Hips, Chest }, new[] { Pelvis, Waist }, new[] { 0.16f });

            Head = head;
            Shoulder = new[] { leftArm, rightArm };
            Thigh = new[] { leftLeg, rightLeg };
            Forearm = new Transform[2];
            Hand = new Transform[2];
            Shin = new Transform[2];
            Foot = new Transform[2];
            head.SetParent(Chest, true);
            for (int i = 0; i < 2; i++)
            {
                Shoulder[i].SetParent(Chest, true);
                Forearm[i] = Bone("Forearm", Shoulder[i], Elbow);
                Hand[i] = Bone("Hand", Forearm[i], Wrist - Elbow);
                Skin(Shoulder[i].Find("Arm"), new[] { Shoulder[i], Forearm[i], Hand[i] }, new[] { Vector3.zero, Elbow, Wrist }, new[] { 0.07f, 0.05f });

                Thigh[i].SetParent(Hips, true);
                Shin[i] = Bone("Shin", Thigh[i], Knee);
                Foot[i] = Bone("Foot", Shin[i], Ankle - Knee);
                Skin(Thigh[i].Find("Leg"), new[] { Thigh[i], Shin[i], Foot[i] }, new[] { Vector3.zero, Knee, Ankle }, new[] { 0.08f, 0.04f });
            }
            Ready = true;
        }

        static Transform Bone(string name, Transform parent, Vector3 local)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            t.localPosition = local;
            return t;
        }

        // 세로로 긴 부위를 마디 높이에서 부드럽게 나눈다. band: 마디 위아래로 섞이는 폭
        static void Skin(Transform part, Transform[] bones, Vector3[] joints, float[] band)
        {
            var source = part.GetComponent<MeshFilter>();
            var old = part.GetComponent<MeshRenderer>();
            if (!skinned.TryGetValue(source.sharedMesh, out var mesh) || !mesh)
            {
                mesh = UnityEngine.Object.Instantiate(source.sharedMesh);
                mesh.name = source.sharedMesh.name + "_Skinned";
                // 몸통은 위로, 팔다리는 아래로 마디가 이어진다
                float direction = Mathf.Sign(joints[joints.Length - 1].y - joints[0].y);
                var vertices = mesh.vertices;
                var weights = new BoneWeight[vertices.Length];
                for (int v = 0; v < vertices.Length; v++)
                {
                    int bone = 0;
                    float share = 0f;
                    for (int j = 1; j < joints.Length; j++)
                    {
                        float past = (vertices[v].y - joints[j].y) * direction;
                        if (past < -band[j - 1]) break;
                        bone = j;
                        share = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-band[j - 1], band[j - 1], past));
                    }
                    weights[v] = new BoneWeight { boneIndex0 = bone, weight0 = bone == 0 ? 1f : share, boneIndex1 = Mathf.Max(0, bone - 1), weight1 = bone == 0 ? 0f : 1f - share };
                }
                var bind = new Matrix4x4[joints.Length];
                for (int j = 0; j < joints.Length; j++) bind[j] = Matrix4x4.Translate(-joints[j]);
                mesh.boneWeights = weights;
                mesh.bindposes = bind;
                skinned[source.sharedMesh] = mesh;
            }

            var go = new GameObject(part.name + "Skin");
            go.layer = part.gameObject.layer;
            go.transform.SetParent(part, false);
            var skin = go.AddComponent<SkinnedMeshRenderer>();
            skin.sharedMesh = mesh;
            skin.bones = bones;
            skin.rootBone = bones[0];
            skin.sharedMaterials = old.sharedMaterials;
            skin.renderingLayerMask = old.renderingLayerMask;
            skin.shadowCastingMode = old.shadowCastingMode;
            // 팔을 뻗어도 화면 밖으로 잘못 판정되지 않게 넉넉하게
            skin.localBounds = new Bounds(Vector3.zero, Vector3.one * 3.2f);
            UnityEngine.Object.DestroyImmediate(old);
            UnityEngine.Object.DestroyImmediate(source);
        }

        /// <summary>발목을 target에 두도록 무릎을 굽힌다. 모두 몸(Hips의 부모) 기준 좌표.</summary>
        public void PlaceFoot(int i, Vector3 target, Quaternion footTurn, Vector3 kneeForward)
        {
            Quaternion hips = Hips.localRotation;
            Vector3 hip = Hips.localPosition + hips * Thigh[i].localPosition;
            float a = Knee.magnitude, b = (Ankle - Knee).magnitude;
            Vector3 d = target - hip;
            float len = Mathf.Clamp(d.magnitude, 0.25f, (a + b) * 0.995f);
            d = d.sqrMagnitude > 1e-6f ? d.normalized : Vector3.down;
            float cos = Mathf.Clamp((a * a + len * len - b * b) / (2f * a * len), -1f, 1f);
            Vector3 bend = Vector3.ProjectOnPlane(kneeForward, d).normalized;
            Vector3 knee = d * (cos * a) + bend * (Mathf.Sqrt(1f - cos * cos) * a);
            Vector3 ankle = d * len;

            Quaternion thigh = Aim(knee, Knee, kneeForward), shin = Aim(ankle - knee, Ankle - Knee, kneeForward);
            Thigh[i].localRotation = Quaternion.Inverse(hips) * thigh;
            Shin[i].localRotation = Quaternion.Inverse(thigh) * shin;
            Foot[i].localRotation = Quaternion.Inverse(shin) * footTurn;
        }

        // 처음에 rest를 향하던 마디가 to를 향하게 하는 회전
        static Quaternion Aim(Vector3 to, Vector3 rest, Vector3 forward) =>
            Quaternion.LookRotation(Vector3.ProjectOnPlane(forward, to), -to) * Quaternion.Inverse(Quaternion.LookRotation(Vector3.ProjectOnPlane(Vector3.forward, rest), -rest));
    }
}
