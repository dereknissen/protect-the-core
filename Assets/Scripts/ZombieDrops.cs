using UnityEngine;

public class ZombieDrops : MonoBehaviour
{
    [System.Serializable]
    public class Drop
    {
        public GameObject prefab;

        [Range(0f, 100f)]
        public float chance;
    }

    public Drop[] drops;

    public float spawnHeight = 0.5f;

    public void DropLoot()
    {
        float roll = Random.Range(0f, 100f);

        foreach (Drop drop in drops)
        {
            if (roll < drop.chance)
            {
                Vector3 position = transform.position;
                position.y += spawnHeight;

                Instantiate(drop.prefab, position,
                    Quaternion.identity);

                return;
            }

            roll -= drop.chance;
        }
    }
}