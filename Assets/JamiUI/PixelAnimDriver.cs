using UnityEngine;

public class PixelAnimDriver : MonoBehaviour
{
    public Transform target;
    public float moveThreshold = 0.0005f;
    public float holdTime = 0.1f;

    Animator anim;
    Vector3 lastPos;
    string dir = "Down";
    float moveTimer;

    void Awake()
    {
        anim = GetComponent<Animator>();
        if (target == null) target = transform.parent;
        lastPos = target.position;
    }

    void LateUpdate()
    {
        Vector3 d = target.position - lastPos;
        lastPos = target.position;

        if (d.sqrMagnitude > moveThreshold * moveThreshold)
        {
            moveTimer = holdTime;
            if (Mathf.Abs(d.x) > Mathf.Abs(d.y)) dir = d.x > 0 ? "Right" : "Left";
            else dir = d.y > 0 ? "Up" : "Down";
        }
        else moveTimer -= Time.deltaTime;

        string prefix = moveTimer > 0 ? "Run_" : "Idle_";
        int hash = Animator.StringToHash(prefix + dir);
        if (!anim.HasState(0, hash)) hash = Animator.StringToHash(prefix + "Down");
        if (!anim.HasState(0, hash)) return;

        if (anim.GetCurrentAnimatorStateInfo(0).shortNameHash != hash)
            anim.Play(hash);
    }
}
