
using UnityEngine;

public class PlayerAnimationController : MonoBehaviour
{
    [Header("Player References")]
    public Animator playerAnimator;

    [Header("Animation Settings")]
    public float movementThreshold = 0.05f;
    [Min(0f)] public float rotationSpeed = 10f;

    private Vector3 previousPosition;

    void Awake()
    {
        if (playerAnimator == null)
        {
            Transform model = transform.Find("TRASHFORM_Player");
            if (model != null)
                playerAnimator = model.GetComponent<Animator>();
        }

        if (playerAnimator == null)
        {
            Debug.LogWarning("Missing Animator on Player/TRASHFORM_Player.", this);
            enabled = false;
            return;
        }

        playerAnimator.applyRootMotion = false;
        previousPosition = transform.position;
    }

    void LateUpdate()
    {
        if (playerAnimator == null)
            return;

        Vector3 movement = transform.position - previousPosition;

        movement.y = 0f;

        float speed = movement.magnitude / Mathf.Max(Time.deltaTime, 0.0001f);

        bool isWalking = speed > movementThreshold;

        playerAnimator.SetBool("IsWalking", isWalking);

        if (isWalking)
        {
            Quaternion facing = Quaternion.LookRotation(movement);
            float turn = 1f - Mathf.Exp(-rotationSpeed * Time.deltaTime);
            transform.rotation = Quaternion.Slerp(transform.rotation, facing, turn);
        }

        previousPosition = transform.position;
    }
}
