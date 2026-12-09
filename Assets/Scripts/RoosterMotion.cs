using UnityEngine;

public sealed class RoosterMotion : MonoBehaviour
{
    Transform torso, head;
    readonly Transform[] shins = new Transform[2], feet = new Transform[2];
    Vector3 previous;
    float phase, drive;
    float windupProgress;
    bool windingUp;

    public void SetWindup(Vector3 heading, float progress)
    {
        windingUp = true;
        windupProgress = progress;
        transform.rotation = Quaternion.LookRotation(heading);
    }

    public void EndWindup() => windingUp = false;

    public void Bind(Transform body, Transform neck, Transform[] legs, Transform[] toes)
    {
        torso = body;
        head = neck;
        legs.CopyTo(shins, 0);
        toes.CopyTo(feet, 0);
        previous = transform.position;
    }

    void LateUpdate()
    {
        float dt = Time.deltaTime;
        if (dt <= 0 || !torso) return;
        Vector3 travel = transform.position - previous;
        previous = transform.position;
        float distance = travel.magnitude;
        float speed = distance / (dt * transform.lossyScale.y);
        if (!windingUp && distance > .0001f)
            transform.rotation = Quaternion.RotateTowards(transform.rotation,
                Quaternion.LookRotation(travel), (330 + 40 * speed) * dt);

        float reach = Mathf.Lerp(.20f, .42f, Mathf.InverseLerp(.8f, 5f, speed));
        phase = Mathf.Repeat(phase + distance / (transform.lossyScale.y * 4 * reach), 1);
        drive = Mathf.MoveTowards(drive, Mathf.Clamp01(speed / .65f), dt * 7);
        float pulse = Mathf.Sin(phase * Mathf.PI * 2);
        torso.localPosition = Vector3.up * (.05f * pulse * pulse * drive);
        head.localPosition = new Vector3(0, -.035f * pulse * pulse, .085f * Mathf.Sin(phase * Mathf.PI * 4)) * drive;
        float scrape = 0;
        if (windingUp)
        {
            scrape = Mathf.Sin(windupProgress * Mathf.PI * 4);
            torso.localPosition = new Vector3(0, -.16f, -.1f);
            head.localPosition = new Vector3(0, -.13f, .14f);
        }
        for (int i = 0; i < 2; i++)
        {
            float cycle = Mathf.Repeat(phase + .5f * i, 1);
            // During stance the foot travels backward as fast as the body travels forward.
            float swing = Mathf.Clamp01((cycle - .5f) * 2);
            float z = cycle < .5f ? reach * (1 - 4 * cycle) : Mathf.Lerp(-reach, reach, Mathf.SmoothStep(0,1,swing));
            float lift = Mathf.Sin(swing * Mathf.PI) * .20f;
            float x = i == 0 ? -.23f : .23f;
            Vector3 ankle = new Vector3(x, .08f + lift * drive, z * drive);
            if (windingUp && i == 0)
                ankle += new Vector3(0, Mathf.Max(0,scrape) * .15f, scrape * .32f);
            Vector3 hip = new Vector3(x, .54f + torso.localPosition.y, 0);
            feet[i].localPosition = ankle;
            feet[i].localRotation = Quaternion.Euler(-14 * Mathf.Sin(2 * Mathf.PI * swing) * drive,0,0);
            shins[i].localPosition = (hip + ankle) * .5f;
            shins[i].localRotation = Quaternion.FromToRotation(Vector3.up, hip - ankle);
            shins[i].localScale = new Vector3(1,(hip-ankle).magnitude,1);
        }
    }
}
