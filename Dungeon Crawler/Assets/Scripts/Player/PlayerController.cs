using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

public class PlayerController : MonoBehaviour {

    //Movement
    [Header("Movement")]
    public float movementSpeed = 10;
    public float maxSpeed = 10;
    public float jumpPower = 10;
    public float jumpMovementFactor = 1f;


    //Attack
    [Header("Attack")]
    public int attackStages;
    public List<float> attackStageDurations;
    public List<float> attackStageMaxIntervals;
    public List<float> attackStageImpulse;
    public GameObject swordHitbox;
    public float swordKnockbackImpulse = 10;


    //Defend
    [Header("Defend")]

    public GameObject shieldHitBox;
    public float shieldKnockbackImpulse = 10;

    public bool isDefending;




    // Public Properties
    

    // State Machine
    [HideInInspector] public StateMachine stateMachine;
    [HideInInspector] public Idle idleState;
    [HideInInspector] public Walking walkingState;
    [HideInInspector] public Jump jumpState;
    [HideInInspector] public Dead deadState;
    [HideInInspector] public Attack attackState;
    [HideInInspector] public Defend defendState;
    // Internal Properties
    [HideInInspector] public Vector2 movementVector;
    [HideInInspector] public bool hasJumpInput;
    [HideInInspector] public bool isGrounded;
    [HideInInspector] public bool isOnSlope;
    [Header("Slope")]
    public float slopeLimit = 45f;
    [HideInInspector] public Vector3 slopeNormal;

    [HideInInspector] public Rigidbody thisRigidbody;
    [HideInInspector] public Collider thisCollider;
    [HideInInspector] public Animator thisAnimator;

    void Awake() {
        thisRigidbody = GetComponent<Rigidbody>();
        thisCollider = GetComponent<Collider>();
        thisAnimator = GetComponent<Animator>();
    }

    // Start is called before the first frame update
    void Start() {
        // StateMachine and its states
        stateMachine = new StateMachine();
        idleState = new Idle(this);
        walkingState = new Walking(this);
        attackState = new Attack(this);
        defendState = new Defend(this);
        jumpState = new Jump(this);
        deadState = new Dead(this);
        stateMachine.ChangeState(idleState);

        // Toggle Hitbox
        swordHitbox.SetActive(false);
        shieldHitBox.SetActive(false);

    }

    // Update is called once per frame
    void Update() {
        // Check game over

        // Create input vector
        bool isUp = Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow);
        bool isDown = Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow);
        bool isLeft = Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow);
        bool isRight = Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow);
        float inputX = isRight ? 1 : isLeft ? -1 : 0;
        float inputY = isUp ? 1 : isDown ? -1 : 0;
        movementVector = new Vector2(inputX, inputY);
        hasJumpInput = Input.GetKey(KeyCode.Space);

        // Update Animator
        float velocity = thisRigidbody.linearVelocity.magnitude;
        float velocityRate = velocity / maxSpeed;
        thisAnimator.SetFloat("fVelocity", velocityRate);

        // Detect ground
        DetectGround();

        //Detect Slope
        DetectSlope();

        // Check Defend Input
        isDefending = Input.GetMouseButton(1);

        
        // StateMachine
        stateMachine.Update();
    }

    void LateUpdate() {
        // StateMachine
        stateMachine.LateUpdate();
    }

    void FixedUpdate() {
        // Aply gravity manually when on slope to prevent sliding down
        Vector3 gravityForce = Physics.gravity * (isOnSlope ? 0.25f : 1f);
        thisRigidbody.AddForce(gravityForce, ForceMode.Acceleration);

        // Limit speed
        LimitSpeed();

        // StateMachine
        stateMachine.FixedUpdate();

    }

    public void OnSwordCollisionEnter(Collider other)
    {
        var otherObject = other.gameObject;
        var otherRigidbody = otherObject.GetComponent<Rigidbody>();
        var isTarget = otherObject.layer == LayerMask.NameToLayer("Target");
        if (isTarget)
        {
            var positionDiff = otherObject.transform.position - gameObject.transform.position;
            var impulseVector = new Vector3(positionDiff.normalized.x, 0, positionDiff.normalized.z);
            impulseVector *= swordKnockbackImpulse;
            otherObject.GetComponent<Rigidbody>().AddForce(impulseVector, ForceMode.Impulse);
        }
    }

    public void OnShieldCollisionEnter(Collider collision)
    {
        var otherObject = collision.gameObject;
        var otherRigidbody = otherObject.GetComponent<Rigidbody>();
        var isTarget = true;
        if (isTarget)
        {
            var positionDiff = otherObject.transform.position - gameObject.transform.position;
            var impulseVector = new Vector3(positionDiff.normalized.x, 0, positionDiff.normalized.z);
            impulseVector *= shieldKnockbackImpulse;
            otherObject.GetComponent<Rigidbody>().AddForce(impulseVector, ForceMode.Impulse);
        }
    }

    public bool AttemptToAttack()
    {
        
            if(Input.GetMouseButtonDown(0))
            {
                var isAttacking = stateMachine.currentStateName == attackState.name;
                var canAttack = !isAttacking || attackState.CanSwitchStages();
                if(canAttack) {
                    var attackStage = isAttacking ? (attackState.stage + 1) : 1;
                    attackState.stage = attackStage;
                    stateMachine.ChangeState(attackState);
                    return true;
                } 

    } return false;
    }

    public bool AttemptToDefend()
    {
        
            if(Input.GetMouseButtonDown(1))
            {               
                stateMachine.ChangeState(attackState);
                 return true;
            

    } return false;
    }

    public Quaternion GetForward() {
        Camera camera = Camera.main;
        float eulerY = camera.transform.eulerAngles.y;
        return Quaternion.Euler(0, eulerY, 0);
    }

    public void RotateBodyToFaceInput( float alpha = 0.225f) {
        if(movementVector.IsZero()) return;

        // Calculate rotation
        Camera camera = Camera.main;
        Vector3 inputVector = new Vector3(movementVector.x, 0, movementVector.y);
        Quaternion q1 = Quaternion.LookRotation(inputVector, Vector3.up);
        Quaternion q2 = Quaternion.Euler(0, camera.transform.eulerAngles.y, 0);
        Quaternion toRotation = q1 * q2;
        Quaternion newRotation = Quaternion.LerpUnclamped(transform.rotation, toRotation, alpha);

        // Apply rotation
        thisRigidbody.MoveRotation(newRotation);
    }

    private void DetectGround() {
        // Reset flag
        isGrounded = false;

        // Detect ground
        Vector3 origin = transform.position;
        Vector3 direction = Vector3.down;
        Bounds bounds = thisCollider.bounds;
        float maxDistance = bounds.size.y * 0.2f;
        LayerMask groundLayer = GameManager.Instance.groundLayer;
        
        if(Physics.Raycast(origin, direction, out RaycastHit hitInfo, maxDistance, groundLayer)) {
            
                isGrounded = true;
            
        }
    }

    private void DetectSlope() {
        
        // Reset flag
        isOnSlope = false;
        slopeNormal = Vector3.zero;

        // Detect ground
        Vector3 origin = transform.position;
        Vector3 direction = Vector3.down;
        float maxDistance = 0.2f;
        LayerMask groundLayer = GameManager.Instance.groundLayer;
        
        if(Physics.Raycast(origin, direction, out RaycastHit slopeHitInfo, maxDistance)) {
                float angle = Vector3.Angle(slopeHitInfo.normal, Vector3.up);
                isOnSlope = angle < slopeLimit && angle != 0;
                slopeNormal = isOnSlope ? slopeHitInfo.normal : Vector3.zero;
            
        } 
       
    }

    private void LimitSpeed()
    {
        Vector3 flatVelocity = new Vector3(thisRigidbody.linearVelocity.x, y:0, thisRigidbody.linearVelocity.z);
        if(flatVelocity.magnitude > maxSpeed) {
            Vector3 limitedVelocity = flatVelocity.normalized * maxSpeed;
            thisRigidbody.linearVelocity = new Vector3(limitedVelocity.x, thisRigidbody.linearVelocity.y, limitedVelocity.z);
        }
    }



}