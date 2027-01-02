
using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public class PlayerMovement : MonoBehaviour
{
    public float moveSpeed = 5f;
    public float gravity = -9.81f;
    [Min(0f)] public float jumpHeight = 1.2f;

    private CharacterController controller;
    private float verticalVelocity;
    private WastePickup pickup;
    private PlayerFoley foley;
    void OnDisable(){if(foley)foley.ResetStride();}

    void Start()
    {
        foley = PlayerFoley.For(gameObject);
        controller = GetComponent<CharacterController>();
        pickup = GetComponent<WastePickup>();
    }

    void Update()
    {
        // The opening cinematic uses Space to skip while gameplay is paused.
        if (Time.timeScale == 0f) return;

        float horizontal = Input.GetAxis("Horizontal");
        float vertical = Input.GetAxis("Vertical");

        Move(new Vector3(horizontal, 0, vertical), Input.GetKeyDown(KeyCode.Space));
    }

    private void Move(Vector3 move, bool jumpPressed)
    {
        bool tookOff = false;
        bool reaching = pickup && pickup.PickingUp;
        move = reaching ? Vector3.zero : Vector3.ClampMagnitude(move, 1f);

        if (controller.isGrounded && verticalVelocity <= 0f)
        {
            tookOff = !reaching && jumpPressed && jumpHeight > 0;
            verticalVelocity = tookOff
                ? Mathf.Sqrt(-2f * gravity * jumpHeight)
                : -2f;
        }

        float dt = Time.deltaTime;
        Vector3 velocity = move * moveSpeed;
        velocity.y = verticalVelocity + 0.5f * gravity * dt;
        verticalVelocity += gravity * dt;

        Vector3 before = transform.position;
        CollisionFlags hits = controller.Move(velocity * dt);
        foley.Moved(transform.position - before, controller.isGrounded, tookOff);
        if ((hits & CollisionFlags.Above) != 0 && verticalVelocity > 0f)
            verticalVelocity = 0f;
    }
}
