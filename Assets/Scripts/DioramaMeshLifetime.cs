using UnityEngine;

// Runtime meshes are native objects and must be released when a hatchling is replaced.
public sealed class DioramaMeshLifetime : MonoBehaviour
{
    internal Mesh owned;
    void OnDestroy()
    {
        if (owned) Destroy(owned);
    }
}
