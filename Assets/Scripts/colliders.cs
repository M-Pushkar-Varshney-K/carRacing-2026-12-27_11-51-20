using UnityEngine;

public class FindColliders : MonoBehaviour
{
    void Start()
    {
        foreach (MeshCollider mc in Resources.FindObjectsOfTypeAll<MeshCollider>())
        {
            string mesh = mc.sharedMesh ? mc.sharedMesh.name : "none";
            Debug.LogError($"COLLIDER on {mc.transform.root.name}/{mc.name}, mesh={mesh}, convex={mc.convex}");
        }
    }
}