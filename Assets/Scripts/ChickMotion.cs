using UnityEngine;

public sealed class ChickMotion : MonoBehaviour
{
    float offset, period;
    public void SetRhythm(int slot)
    {
        offset = slot * 2.37f;
        period = 4.2f + (slot % 5) * .43f;
    }
    void LateUpdate()
    {
        float t = Time.time + offset;
        float beat = Mathf.Repeat(t, period);
        // Two quick dips, followed by a longer pause to look around.
        float Peck(float time) => time > 0 && time < .42f ? Mathf.Sin(Mathf.PI * time / .42f) : 0;
        float dip = Peck(beat) + Peck(beat - .57f);
        float glance = Mathf.Sin(t * 1.15f) * Mathf.SmoothStep(0,1,Mathf.Clamp01(beat-1));
        transform.localRotation = Quaternion.Euler(-28*dip, 13*glance, 3*glance);
        transform.localPosition = new Vector3(0,.012f*Mathf.Sin(t*3)-.065f*dip,-.055f*dip);
    }
}
