using System;
using UnityEngine;

namespace YukazeRanch
{
    public sealed class SimpleResidentAnimator : MonoBehaviour
    {
        private Transform body;
        private Transform leftArm;
        private Transform rightArm;
        private Transform leftLeg;
        private Transform rightLeg;
        private Quaternion leftArmBase;
        private Quaternion rightArmBase;
        private Quaternion leftLegBase;
        private Quaternion rightLegBase;
        private Vector3 bodyBasePosition;
        private float targetMotion;
        private float motion;
        private bool running;

        private void Start()
        {
            body = FindPart("BodyPivot");
            leftArm = FindPart("ArmPivot_01");
            rightArm = FindPart("ArmPivot_02");
            leftLeg = FindPart("LegPivot_01");
            rightLeg = FindPart("LegPivot_02");

            if (body != null)
            {
                bodyBasePosition = body.localPosition;
            }
            if (leftArm != null) leftArmBase = leftArm.localRotation;
            if (rightArm != null) rightArmBase = rightArm.localRotation;
            if (leftLeg != null) leftLegBase = leftLeg.localRotation;
            if (rightLeg != null) rightLegBase = rightLeg.localRotation;
        }

        public void SetMotion(float amount, bool isRunning)
        {
            targetMotion = Mathf.Clamp01(amount);
            running = isRunning;
        }

        private void Update()
        {
            motion = Mathf.MoveTowards(motion, targetMotion, Time.deltaTime * 5f);
            var frequency = running ? 11f : 7.4f;
            var amplitude = running ? 31f : 22f;
            var swing = Mathf.Sin(Time.time * frequency) * amplitude * motion;

            ApplyRotation(leftArm, leftArmBase, swing);
            ApplyRotation(rightArm, rightArmBase, -swing);
            ApplyRotation(leftLeg, leftLegBase, -swing * 0.78f);
            ApplyRotation(rightLeg, rightLegBase, swing * 0.78f);

            if (body != null)
            {
                var bob = Mathf.Abs(Mathf.Sin(Time.time * frequency)) * 0.045f * motion;
                body.localPosition = bodyBasePosition + Vector3.up * bob;
            }
        }

        private Transform FindPart(string token)
        {
            return Array.Find(GetComponentsInChildren<Transform>(true), item => item.name.Contains(token));
        }

        private static void ApplyRotation(Transform part, Quaternion baseRotation, float angle)
        {
            if (part != null)
            {
                part.localRotation = baseRotation * Quaternion.Euler(angle, 0f, 0f);
            }
        }
    }
}
