
using UnityEngine;

public class PlayerController : MonoBehaviour
{

    float playerHeight = 2f;

    [SerializeField] Transform orientation;
    [SerializeField] Camera cam;

    [SerializeField] GameObject ui;

    public Animator animator;

    [Header("Movement")]
    public float maxSpeed = 14f;
    public float accelerate = 10f;
    public float airAccelerate = 0.7f;
    public float forwardSpeed = 5f;
    public float backSpeed = 5f;
    public float sideSpeed = 7f;

    [Header("Jumping")]
    public float jumpForce = 5f;
    public bool autoBhop = true;
    bool wishJump = false;
    public bool jumping = false;

    [Header("Ground Detection")]
    [SerializeField] LayerMask groundMask;
    public bool isGrounded;
    float groundDistance = 0.5f;

    [Header("Friction")]
    public float friction = 4f;
    float edgeFriction = 2f;
    float stopSpeed = 2f;

    [Header("Keybinds")]
    [SerializeField] KeyCode jumpKey = KeyCode.Space;
    [SerializeField] KeyCode sprintKey = KeyCode.LeftShift;
    [SerializeField] KeyCode crouchKey = KeyCode.LeftControl;

    Rigidbody rb;

    public Vector3 wishdir;
    public float TOTALVELOCITY;
    float wishspeed;

    float horizontalMovement;
    float verticalMovement;

    Vector3 moveDirection;
    Vector3 slopeMoveDirection;

    RaycastHit slopeHit;
    public float slopeLimit = 50f;
    Vector3 groundNormal;
    GameObject groundObject;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        rb.freezeRotation = true;
    }

    void Update()
    {
        //isGrounded = Physics.CheckSphere(transform.position - new Vector3(0, 1, 0), groundDistance, groundMask); // this should be changed when planets are added
        
        CheckGrounded();

        MyInput();
        HandleMovement();

        if (wishJump)
        {
            Jump();
        }


        slopeMoveDirection = Vector3.ProjectOnPlane(moveDirection, slopeHit.normal);
    }

    

    void CheckGrounded()
    {
        var movingUp = rb.linearVelocity.y > 0f;
        
        RaycastHit groundCheckHit;
        //Physics.CheckSphere(transform.position - new Vector3(0, 1, 0), groundDistance, groundMask);
        Physics.Raycast(transform.position - new Vector3(0, 0.95f, 0), new Vector3(0,-0.051f,0), out groundCheckHit, 0.051f, groundMask);
        //Physics.SphereCast(transform.position - new Vector3(0, 0.95f, 0), groundDistance, new Vector3(0,-0.2f,0), out groundCheckHit, 1, groundMask);
        float groundSteepness = Vector3.Angle(Vector3.up, groundCheckHit.normal);
        if (groundCheckHit.collider == null || groundSteepness > slopeLimit || (jumping && movingUp))
        {
            SetGround(null);

            isGrounded = false;
        }
        else
        {

            groundNormal = groundCheckHit.normal;
            SetGround(groundCheckHit.collider.gameObject);
            isGrounded = true;

        }
    }


    private void SetGround(GameObject obj)
    {

        if (obj != null)
        {

            groundObject = obj;
            //rb.velocity = new Vector3(rb.velocity.x, 0, rb.velocity.z);

        }
        else
            groundObject = null;

    }

    void MyInput()
    {
        horizontalMovement = Input.GetAxisRaw("Horizontal");
        verticalMovement = Input.GetAxisRaw("Vertical");

        if (Input.GetKeyDown(jumpKey))
            wishJump = true;
        if (!Input.GetKey(jumpKey))
        { 
            wishJump = false;
            jumping = false;
        }

        moveDirection = orientation.forward * verticalMovement + orientation.right * horizontalMovement;
    }

    private bool OnSlope()
    {
        if (Physics.Raycast(transform.position, Vector3.down, out slopeHit, playerHeight / 2 + 0.5f)) // should also be changed for planets update
        {
            if (slopeHit.normal != Vector3.up)
            {
                return true;
            }
            else
            {
                return false;
            }
        }
        return false;
    }

    void Jump()
    {
        //rb.AddForce(transform.up * jumpForce, ForceMode.Impulse);
        if(!autoBhop)
            wishJump = false;
        if (isGrounded)
        {
            rb.linearVelocity = new Vector3(rb.linearVelocity.x, jumpForce, rb.linearVelocity.z);
            jumping = true;
        }
        
    }

    private void Acceleration()
    {
        float addspeed, accelspeed, currentspeed;

        currentspeed = Vector3.Dot(rb.linearVelocity, wishdir);
        addspeed = wishspeed - currentspeed;
        if (addspeed <= 0)
            return;
        accelspeed = accelerate * Time.fixedDeltaTime * wishspeed;
        if (accelspeed > addspeed)
            accelspeed = addspeed;

        rb.linearVelocity += new Vector3(accelspeed * wishdir.x, accelspeed * wishdir.y, accelspeed * wishdir.z);
    }
    private void Acceleration(Vector3 wishvel)
    {

        float addspeed, accelspeed;
        Vector3 pushvec;

        //if (wishspeed == 0)
        //    return;

        pushvec = wishvel - rb.linearVelocity;
        addspeed = pushvec.magnitude;
        pushvec.Normalize();

        accelspeed = accelerate * Time.fixedDeltaTime * addspeed;
        if (accelspeed > addspeed)
            accelspeed = addspeed;

        rb.linearVelocity += new Vector3(accelspeed * pushvec.x, accelspeed * pushvec.y, accelspeed * pushvec.z);
    }

    private void AirAcceleration(Vector3 wishveloc)
    {
        float addspeed, wishspd, accelspeed, currentspeed;

        wishspd = wishveloc.magnitude;
        wishveloc = wishveloc.normalized;
        if (wishspd > 3)
            wishspd = 3;
        currentspeed = Vector3.Dot(rb.linearVelocity, wishveloc);
        addspeed = wishspd - currentspeed;
        if (addspeed <= 0)
            return;
        
        accelspeed = airAccelerate * wishspeed * Time.fixedDeltaTime;
        if (accelspeed > addspeed)
            accelspeed = addspeed;

        rb.linearVelocity += new Vector3(accelspeed * wishveloc.x, accelspeed * wishveloc.y, accelspeed * wishveloc.z);

    }

    private void HandleMovement()
    {
        Vector3 wishvel;
        //float fmove, smove;

        //AngleVectors(sv_player->v.angles, forward, right, up);

        // fmove = cmd.forwardmove;
        // smove = cmd.sidemove;

        //if (rb.velocity.y <= 0f)
        //    jumping = false;

        wishvel = moveDirection;
        //wishvel *= maxSpeed;

        wishvel.x = orientation.forward.x * (forwardSpeed * verticalMovement) + orientation.right.x * (sideSpeed * horizontalMovement);
        wishvel.z = orientation.forward.z * (forwardSpeed * verticalMovement) + orientation.right.z * (sideSpeed * horizontalMovement);

        /*if ((int)sv_player->v.movetype != MOVETYPE_WALK)
            wishvel[2] = cmd.upmove;
        else
            wishvel[2] = 0;*/

        wishvel.y = 0;

        TOTALVELOCITY = new Vector3(rb.linearVelocity.x, 0, rb.linearVelocity.z).magnitude;

        wishdir = wishvel;
        wishspeed = wishdir.magnitude;
        wishdir.Normalize();
        if (wishspeed > maxSpeed)
        {
            wishvel = wishvel * (maxSpeed / wishspeed);
            wishspeed = maxSpeed;
        }

        else if (isGrounded)
        { 
            Friction();
            Acceleration();
        }
        else
        {   // not on ground, so little effect on velocity
            AirAcceleration(wishvel);
        }
    }

    private void Friction()
    {
        if (wishJump)
            return;
        Vector3 vel;
        float speed, newspeed, control;
        //Vector3 start = new Vector3();
        //Vector3 stop = new Vector3();
        //trace_t trace;

        vel = rb.linearVelocity;

        speed = Mathf.Sqrt(vel.x * vel.x + vel.z * vel.z);
        if (speed == 0)
            return;

        /* if the leading edge is over a dropoff, increase friction
        start.x = stop.x = origin[0] + vel.x / speed * 16;
        start.y = stop.y = origin.y + vel.y / speed * 16;
        start.z = origin.z + sv_player->v.mins[2];
        stop.z = start.z - 34;

        //trace = SV_Move(start, vec3_origin, vec3_origin, stop, true, sv_player);

        if (trace.fraction == 1.0)
            friction = friction * sv_edgefriction.value;
        else
            friction = friction;*/

        // apply friction	
        control = speed < stopSpeed ? stopSpeed : speed;
        newspeed = speed - Time.fixedDeltaTime * control * friction;

        if (newspeed < 0)
            newspeed = 0;
        newspeed /= speed;

        rb.linearVelocity = new Vector3(rb.linearVelocity.x * newspeed, rb.linearVelocity.y, rb.linearVelocity.z * newspeed);
    }


}

