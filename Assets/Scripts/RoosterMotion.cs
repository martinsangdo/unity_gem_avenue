using UnityEngine;

public sealed class RoosterMotion : MonoBehaviour
{
    Transform torso,head,tail,eyes;
    Transform[] wings;
    float offset;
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

    public void Bind(Transform body, Transform neck, Transform[] legs, Transform[] toes,
        Transform[] flight,Transform plumes,Transform gaze)
    {
        torso = body;
        head = neck;
        wings=flight;tail=plumes;eyes=gaze;
        offset=transform.position.x*.39f+transform.position.z*.74f;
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
        // A reset teleports the guardian. Never play the whole return as one stride.
        if(distance>2f) { distance=0;drive=0; }
        float size=Mathf.Max(.01f,transform.lossyScale.y);
        float speed=distance/(dt*size);
        if (!windingUp && distance > .0001f)
            transform.rotation = Quaternion.RotateTowards(transform.rotation,
                Quaternion.LookRotation(travel), (330 + 40 * speed) * dt);

        float reach = Mathf.Lerp(.20f, .42f, Mathf.InverseLerp(.8f, 5f, speed));
        phase = Mathf.Repeat(phase + distance / (size * 4 * reach), 1);
        drive = Mathf.MoveTowards(drive, Mathf.Clamp01(speed / .65f), dt * 7);
        float pulse = Mathf.Sin(phase * Mathf.PI * 2);
        float clock=Time.time+offset;
        float breath=Mathf.Sin(clock*2.7f);
        float running=Mathf.SmoothStep(0,1,Mathf.InverseLerp(1.8f,5,speed))*drive;
        float bounce=.067f*pulse*pulse*drive;
        torso.localPosition=Vector3.up*(bounce+.014f*breath*(1-drive));
        torso.localRotation=Quaternion.Euler(0,0,drive*pulse*2.5f);
        float scan=windingUp?0:(1-drive)*Mathf.Sin(clock*1.8f);
        // Rotate about the base of the neck, keeping the head steadier than
        // the breast with a slight lead into the next step.
        var pivot=new Vector3(0,1.13f,.19f);
        head.localRotation=Quaternion.Euler(5*running,22*scan,5*scan-2*pulse*drive);
        head.localPosition=pivot-head.localRotation*pivot+
            new Vector3(0,-.76f*bounce,.086f*Mathf.Sin(phase*Mathf.PI*4)*drive);
        if(windingUp) eyes.localScale=Vector3.one;
        else AnimalArt.Blink(eyes,clock,3.72f);
        float brace=windingUp?Mathf.SmoothStep(0,1,windupProgress):0;
        tail.localRotation=Quaternion.Euler(4*breath+drive*8*Mathf.Sin(phase*4*Mathf.PI-.8f)-12*running+14*brace,
            7*scan+6*drive*pulse,0);
        float scrape = 0;
        if (windingUp)
        {
            scrape = Mathf.Sin(windupProgress * Mathf.PI * 4);
            torso.localRotation=Quaternion.identity;
            torso.localPosition = new Vector3(0,-.12f-.055f*brace,-.1f);
            head.localRotation=Quaternion.Euler(6+11*brace,0,0);
            head.localPosition=pivot-head.localRotation*pivot+new Vector3(0,-.10f,.10f);
            tail.localRotation=Quaternion.Euler(12+14*brace,4*scrape,0);
        }
        for (int i = 0; i < 2; i++)
        {
            float side=i==0?-1:1;
            float spread=windingUp?28+43*brace:4+2*breath+running*(34+13*pulse);
            wings[i].localRotation=Quaternion.Euler(7*drive*pulse,-side*spread*.56f,side*spread);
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
