using DG.Tweening;
using Unity.GraphToolkit.Editor;
using UnityEngine;

public class PlayerController : MonoBehaviour
{
	private CharacterController _characterController;
	public Transform CameraTransform;
	public float MovementSpeed = 10f, sprintMultiplier = 1.6f, RotationSpeed = 0.1f, JumpForce = 10f, Gravity = -30f;
	public float MinPitch = -85f, MaxPitch = 85f;
	public float OriginalMoveSpeed = 10f;

	public bool freeze;

	// The time in seconds it takes to reach target movement speed. Smaller = snappier
	public float AccelTime = 0.1f;
	private float lastAttackTime;

	[Header("Shooting")]
	public Bullet bullet;
	public float attackCooldown = 0.1f;
	public Transform launchSpot;
	public ParticleSystem shootParticleSystem;
	public AudioClip shootSound;

	private float _rotationY;
	private float _rotationX;
	private float _vertVelocity;
	private Vector3 grappleDirection;

    private Vector3 _horizontalVelocity;
	private Vector3 _smoothDampRef;
	private AudioSource audioSource;

	[Header("Grapple Pull")]
	public float grapplePullSpeed = 25f;
	public float grappleStopDistance = 1.5f;
	private float grappleSpeedBoost;
	private float soarTimer = 0f;
	private bool isBoosted = false;

	private bool _isPulling;
	private Vector3 _pullTarget;
	public bool IsPulling => _isPulling;

	void Start()
	{
        grappleSpeedBoost = grapplePullSpeed * 1.2f;
        _characterController = GetComponent<CharacterController>();
		audioSource = GetComponent<AudioSource>();
		lastAttackTime = Time.time;


	}

    public void Move(Vector2 movementVector, bool isSprinting)
	{
        if (freeze)
        {
            _horizontalVelocity = Vector3.zero;
            _smoothDampRef = Vector3.zero;
            _vertVelocity = 0f;
            return;
        }

		if(isBoosted && _characterController.isGrounded)
		{
			isBoosted = false;
			MovementSpeed = OriginalMoveSpeed;
			soarTimer = 0f;
		}
		if (soarTimer > 0f)
		{
			if (grappleDirection.y < 0f)
			{
				_vertVelocity += grappleDirection.y * (soarTimer * 0.5f);
				MovementSpeed += -grappleDirection.y * (soarTimer * 2f);
                soarTimer -= Time.deltaTime * 0.5f;
            }
			else
			{
				_vertVelocity = grappleDirection.y  * grapplePullSpeed * (1.5f * soarTimer);
                soarTimer -= Time.deltaTime;
            }
        }
        if (_isPulling)
        {
            Vector3 toTarget = _pullTarget - transform.position;

            if (toTarget.magnitude <= grappleStopDistance)
            {
                StopPull();
                return;
            }

            float step = Mathf.Min(grapplePullSpeed * Time.deltaTime, toTarget.magnitude);
            CollisionFlags flags = _characterController.Move(toTarget.normalized * step);

            // Hit a wall or ceiling on the way: end the pull so you can't get stuck
            if ((flags & (CollisionFlags.Sides | CollisionFlags.Above)) != 0)
                StopPull();

            return;
        }

        if (_characterController.isGrounded && _vertVelocity < 0f)
		{
			_vertVelocity = -2f; // small push keeps the controller grounded
		}

		_vertVelocity += Gravity * Time.deltaTime;

		float speed = isSprinting ? MovementSpeed * sprintMultiplier : MovementSpeed;

		Vector2 input = Vector2.ClampMagnitude(movementVector, 1f);
		Vector3 targetVelocity = (transform.forward * input.y + transform.right * input.x) * speed;

		_horizontalVelocity = Vector3.SmoothDamp(_horizontalVelocity, targetVelocity, ref _smoothDampRef, AccelTime);

		Vector3 move = _horizontalVelocity;
		move.y = _vertVelocity;

		_characterController.Move(move * Time.deltaTime);
	}

	public void Rotate(Vector2 rotationVector)
	{
		_rotationY += rotationVector.x * RotationSpeed;
		transform.localRotation = Quaternion.Euler(0, _rotationY, 0);

		_rotationX -= rotationVector.y * RotationSpeed;
		_rotationX = Mathf.Clamp(_rotationX, MinPitch, MaxPitch);
		CameraTransform.localRotation = Quaternion.Euler(_rotationX, 0, 0);
	}

	public void ResetRotation()
	{
		_rotationX = 0;
		transform.localRotation = Quaternion.Euler(0, transform.rotation.y * -1, 0);
		CameraTransform.localRotation = Quaternion.Euler(CameraTransform.rotation.x * -1, 0, 0);
	}

	public void Jump()
	{
		if (freeze) return;
		if (_isPulling) return;

		if (_characterController.isGrounded)
		{
			_vertVelocity = JumpForce;
		}
	}

	public void Shoot()
	{
		if (lastAttackTime + attackCooldown <= Time.time)
		{
			Bullet b = Instantiate(bullet);
			b.Launch(launchSpot.position, launchSpot.forward);
			//shootParticleSystem.Play();
			audioSource.PlayOneShot(shootSound, 0.1f);
			lastAttackTime = Time.time;
		}
	}

    public void StartPull(Vector3 target)
    {
        _isPulling = true;
        _pullTarget = target;
        _horizontalVelocity = Vector3.zero;
        _smoothDampRef = Vector3.zero;
        _vertVelocity = 0f;
    }

    public void StopPull()
    {
        if (!_isPulling) return;
        _isPulling = false;

		grappleDirection = (_pullTarget - transform.position).normalized;

        _vertVelocity = grappleDirection.y * grapplePullSpeed;
		soarTimer = 1.0f; 
		MovementSpeed = grappleSpeedBoost;
		isBoosted = true;
    }
}
