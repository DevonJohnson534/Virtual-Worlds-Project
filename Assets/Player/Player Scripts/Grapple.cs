using UnityEngine;
using UnityEngine.InputSystem;

public class Grapple : MonoBehaviour
{
    [Header("Refrences")]
    private PlayerController pm;
    public Transform cam;
    public Transform gunTip;
    public LayerMask isGrappleable;
    public LineRenderer lr;

    [Header("Grappling")]
    public float maxGrappleDistance = 25f;
    public float grappleDelayTime = 1f;

    public Vector3 grapplePoint;

    [Header("Cooldown")]
    public float grapplingCd = 1;
    public float grapplingCdTimer;

    public bool grappling;
    private bool pulling;

    private void Start()
    {
        pm = GetComponent<PlayerController>();
        lr.positionCount = 2;
        lr.enabled = false;
    }

    private void Update()
    {
        if (Keyboard.current.qKey.wasPressedThisFrame) StartGrapple();

        if (grapplingCdTimer > 0)
            grapplingCdTimer -= Time.deltaTime;

        if (grappling && pulling && (!pm.IsPulling || Keyboard.current.spaceKey.wasPressedThisFrame)) StopGrapple();
    }

    private void LateUpdate()
    {
        if (grappling)
            lr.SetPosition(0, gunTip.position);
    }

    private void StartGrapple()
    {
        if (grapplingCdTimer > 0) return;

        grappling = true;

        RaycastHit hit;
        if(Physics.Raycast(cam.position, cam.forward, out hit, maxGrappleDistance, isGrappleable))
        {
            grapplePoint = hit.point;
            pm.freeze = true;
            Invoke(nameof(ExecuteGrapple), grappleDelayTime);
        } else
        {
            grapplePoint = cam.position + cam.forward * maxGrappleDistance;

            Invoke(nameof(StopGrapple), grappleDelayTime);
        }

        lr.enabled = true;
        lr.SetPosition(1, grapplePoint);
    }

    private void ExecuteGrapple()
    {
        pm.freeze = false;
        pm.StartPull(grapplePoint);
        pulling = true;
    }

    private void StopGrapple()
    {
        CancelInvoke(nameof(ExecuteGrapple));

        grappling = false;
        pulling = false;

        pm.freeze = false;
        pm.StopPull();

        grapplingCdTimer = grapplingCd;

        lr.enabled = false;
    }
}
