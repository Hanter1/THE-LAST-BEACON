using System;
using TheLastBeacon.Application.Input;

namespace TheLastBeacon.Application.Movement
{
    /// <summary>
    /// Camera-relative ground motion. Diagonal input is normalized here.
    /// Attack, dodge, and block are not parameters and are not read.
    /// </summary>
    public static class PlayerMotor
    {
        const float MoveEpsilon = 0.0001f;

        public static PlayerMotorStep Advance(
            InputVector2 move,
            bool jumpPressed,
            bool sprintHeld,
            float cameraYawDegrees,
            float currentFacingYawDegrees,
            float verticalSpeed,
            bool grounded,
            PlayerMotorTuning tuning,
            float deltaTime)
        {
            if (tuning == null)
            {
                throw new ArgumentNullException(nameof(tuning));
            }

            if (deltaTime < 0f)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(deltaTime),
                    deltaTime,
                    "Delta time cannot be negative.");
            }

            var step = new PlayerMotorStep();
            step.VerticalSpeed = verticalSpeed;
            step.FacingYawDegrees = currentFacingYawDegrees;

            if (deltaTime == 0f)
            {
                return step;
            }

            float inputX;
            float inputY;
            Normalize(move.X, move.Y, out inputX, out inputY);

            float velocityX = 0f;
            float velocityZ = 0f;
            if ((inputX * inputX) + (inputY * inputY) > MoveEpsilon)
            {
                float yawRadians = cameraYawDegrees * ((float)Math.PI / 180f);
                float sin = (float)Math.Sin(yawRadians);
                float cos = (float)Math.Cos(yawRadians);
                float worldX = (cos * inputX) + (sin * inputY);
                float worldZ = (-sin * inputX) + (cos * inputY);
                float speed = sprintHeld ? tuning.SprintSpeed : tuning.WalkSpeed;
                velocityX = worldX * speed;
                velocityZ = worldZ * speed;
                float desiredYaw = (float)Math.Atan2(worldX, worldZ) * (180f / (float)Math.PI);
                step.FacingYawDegrees = RotateTowards(
                    currentFacingYawDegrees,
                    desiredYaw,
                    tuning.RotationDegreesPerSecond * deltaTime);
            }

            step.VelocityX = velocityX;
            step.VelocityZ = velocityZ;
            step.VerticalSpeed = NextVerticalSpeed(verticalSpeed, grounded, jumpPressed, tuning, deltaTime);
            return step;
        }

        static void Normalize(float x, float y, out float normalizedX, out float normalizedY)
        {
            float magnitude = (float)Math.Sqrt((x * x) + (y * y));
            if (magnitude < 0.01f)
            {
                normalizedX = 0f;
                normalizedY = 0f;
                return;
            }

            if (magnitude > 1f)
            {
                normalizedX = x / magnitude;
                normalizedY = y / magnitude;
                return;
            }

            normalizedX = x;
            normalizedY = y;
        }

        static float NextVerticalSpeed(
            float verticalSpeed,
            bool grounded,
            bool jumpPressed,
            PlayerMotorTuning tuning,
            float deltaTime)
        {
            if (grounded && jumpPressed)
            {
                return tuning.JumpSpeed;
            }

            if (grounded && verticalSpeed <= 0f)
            {
                return tuning.GroundStick;
            }

            return verticalSpeed + (tuning.Gravity * deltaTime);
        }

        static float RotateTowards(float current, float desired, float maxStep)
        {
            float delta = desired - current;
            delta = delta % 360f;
            if (delta > 180f)
            {
                delta -= 360f;
            }

            if (delta < -180f)
            {
                delta += 360f;
            }

            if (delta > maxStep)
            {
                delta = maxStep;
            }
            else if (delta < -maxStep)
            {
                delta = -maxStep;
            }

            return current + delta;
        }
    }
}
