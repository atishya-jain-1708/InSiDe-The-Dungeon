using UnityEngine;

public class BoneBreakingEffect : MonoBehaviour
{
    [Header("Bone Fragment Settings")]
    public GameObject boneFragmentPrefab;
    public int fragmentCount = 8;

    [Header("Explosion Settings")]
    public float horizontalForce = 3f;
    public float upwardForce = 4f;
    public float torqueForce = 180f;

    public void PlayEffect()
    {
        if (boneFragmentPrefab == null)
        {
            Debug.LogError("Bone Fragment Prefab is not assigned!");
            return;
        }

        for (int i = 0; i < fragmentCount; i++)
        {
            Vector3 spawnPosition = transform.position;

            GameObject fragment = Instantiate(
                boneFragmentPrefab,
                spawnPosition,
                Quaternion.identity
            );

            BoneFragment bone = fragment.GetComponent<BoneFragment>();

            if (bone != null)
            {
                Vector2 force = new Vector2(
                    Random.Range(-horizontalForce, horizontalForce),
                    Random.Range(1f, upwardForce)
                );

                float torque = Random.Range(-torqueForce, torqueForce);

                bone.Launch(force, torque);
            }
        }

        Debug.Log("Skeleton1 bone-breaking effect activated!");
    }
}