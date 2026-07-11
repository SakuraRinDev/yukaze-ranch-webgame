using UnityEngine;

namespace YukazeRanch
{
    [RequireComponent(typeof(CharacterController))]
    public sealed class RanchPlayerController : MonoBehaviour
    {
        [SerializeField] private Transform cameraTransform;
        [SerializeField] private SimpleResidentAnimator residentAnimator;
        [SerializeField] private RanchHud hud;
        [SerializeField] private float walkSpeed = 4.2f;
        [SerializeField] private float runSpeed = 6.4f;
        [SerializeField] private float dashSpeed = 10.5f;
        [SerializeField] private float dashDuration = 0.32f;
        [SerializeField] private float dashCooldown = 2.2f;
        [SerializeField] private float turnSpeed = 12f;
        [SerializeField] private float interactionRadius = 2.1f;

        private CharacterController controller;
        private Vector3 verticalVelocity;
        private RanchInteractable interactionTarget;
        private float interactionProgress;
        private Vector3 spawnPosition;
        private bool controlsEnabled = true;
        private float dashTimeRemaining;
        private float dashCooldownRemaining;
        private Vector3 lastMoveDirection;

        public void Configure(Transform view, SimpleResidentAnimator animator, RanchHud ranchHud)
        {
            cameraTransform = view;
            residentAnimator = animator;
            hud = ranchHud;
        }

        private void Awake()
        {
            controller = GetComponent<CharacterController>();
            spawnPosition = transform.position;
        }

        private void Update()
        {
            if (!controlsEnabled)
            {
                residentAnimator?.SetMotion(0f, false);
                hud?.HidePrompt();
                return;
            }

            UpdateMovement();
            UpdateInteraction();

            if (transform.position.y < -8f)
            {
                controller.enabled = false;
                transform.position = spawnPosition;
                verticalVelocity = Vector3.zero;
                controller.enabled = true;
            }
        }

        public void SetControlEnabled(bool enabled)
        {
            controlsEnabled = enabled;
            interactionProgress = 0f;
            if (!enabled)
            {
                RanchTouchInput.Reset();
            }
        }

        private void UpdateMovement()
        {
            var touchMove = RanchTouchInput.Move;
            var input = new Vector2(
                Mathf.Clamp(Input.GetAxisRaw("Horizontal") + touchMove.x, -1f, 1f),
                Mathf.Clamp(Input.GetAxisRaw("Vertical") + touchMove.y, -1f, 1f));
            input = Vector2.ClampMagnitude(input, 1f);

            var forward = cameraTransform != null ? cameraTransform.forward : Vector3.forward;
            var right = cameraTransform != null ? cameraTransform.right : Vector3.right;
            forward.y = 0f;
            right.y = 0f;
            forward.Normalize();
            right.Normalize();

            var movement = forward * input.y + right * input.x;
            if (movement.sqrMagnitude > 0.001f)
            {
                lastMoveDirection = movement.normalized;
            }
            dashCooldownRemaining = Mathf.Max(0f, dashCooldownRemaining - Time.deltaTime);
            dashTimeRemaining = Mathf.Max(0f, dashTimeRemaining - Time.deltaTime);
            var dashRequested = Input.GetKeyDown(KeyCode.Space) || RanchTouchInput.ConsumeDashPressed();
            if (dashRequested && dashCooldownRemaining <= 0f)
            {
                if (movement.sqrMagnitude <= 0.001f)
                {
                    movement = lastMoveDirection.sqrMagnitude > 0.001f ? lastMoveDirection : transform.forward;
                }
                dashTimeRemaining = dashDuration;
                dashCooldownRemaining = dashCooldown;
                RanchFeedback.PlayDash();
            }

            var autoRun = RanchTouchInput.HasTouchInput && touchMove.magnitude > 0.82f;
            var running = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift) || RanchTouchInput.SprintHeld || autoRun;
            var dashing = dashTimeRemaining > 0f;
            var speed = dashing ? dashSpeed : running ? runSpeed : walkSpeed;

            if (movement.sqrMagnitude > 0.001f)
            {
                movement.Normalize();
                var targetRotation = Quaternion.LookRotation(movement, Vector3.up);
                transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, turnSpeed * Time.deltaTime);
            }

            if (controller.isGrounded && verticalVelocity.y < 0f)
            {
                verticalVelocity.y = -2f;
            }
            else
            {
                verticalVelocity.y += Physics.gravity.y * 2f * Time.deltaTime;
            }

            controller.Move((movement * speed + verticalVelocity) * Time.deltaTime);
            residentAnimator?.SetMotion(dashing ? 1f : input.magnitude, running || dashing);
            hud?.SetDashCooldown(dashCooldownRemaining / Mathf.Max(0.01f, dashCooldown));
        }

        private void UpdateInteraction()
        {
            var game = RanchGameManager.Instance;
            var assistedRadius = interactionRadius + (RanchTouchInput.HasTouchInput ? 0.55f : 0f);
            var nearest = RanchInteractable.FindClosest(transform.position, assistedRadius, game);
            if (nearest != interactionTarget)
            {
                interactionTarget = nearest;
                interactionProgress = 0f;
            }

            if (interactionTarget == null || game == null)
            {
                hud?.HidePrompt();
                return;
            }

            var canInteract = interactionTarget.CanInteract(game);
            var actionHeld = Input.GetKey(KeyCode.E) || RanchTouchInput.ActionHeld;
            if (canInteract && actionHeld)
            {
                interactionProgress += Time.deltaTime;
                var look = interactionTarget.transform.position - transform.position;
                look.y = 0f;
                if (look.sqrMagnitude > 0.01f)
                {
                    var targetRotation = Quaternion.LookRotation(look.normalized, Vector3.up);
                    transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, turnSpeed * 1.35f * Time.deltaTime);
                }
            }
            else
            {
                interactionProgress = Mathf.Max(0f, interactionProgress - Time.deltaTime * 2.4f);
            }

            var duration = Mathf.Max(0.08f, interactionTarget.HoldDuration);
            hud?.ShowPrompt(
                interactionTarget.GetPrompt(game),
                interactionProgress / duration,
                canInteract,
                duration > 0.5f);

            if (canInteract && interactionProgress >= duration)
            {
                game.CompleteInteraction(interactionTarget);
                interactionTarget = null;
                interactionProgress = 0f;
                hud?.HidePrompt();
            }
        }
    }
}
