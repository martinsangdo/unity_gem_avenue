using UnityEngine;

internal abstract class ExpeditionMap
{
    protected ExpeditionMap(Material material, Transform root) { }
    public abstract Vector3 Move(Vector3 from, Vector3 delta);
    public abstract bool Tick(float dt, Vector3 pos, int stage, bool carrying);
    public abstract bool IsChaseSheltered(Vector3 position,int stage);
    public abstract Vector3 Pickup(int stage);
    public abstract Vector3 Goal(int stage);
    public abstract void ShowProgress(int count);
    public abstract string Hint(int stage, bool carrying);
}
