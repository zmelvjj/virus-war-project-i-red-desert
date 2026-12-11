using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class EndingEntityEmitter : MonoBehaviour
{
    [SerializeField] GameObject entityPrefab;
    [SerializeField, Min(0f)] float entitiesPerSecond = 8f;
    [SerializeField, Min(0f)] float entitySpeed = 4f;

    readonly List<(Transform entity, Vector3 direction)> m_Entities = new();
    bool m_IsEmitting;
    float m_SpawnProgress;

    public void StartEmission()
    {
        if (m_IsEmitting)
            return;

        m_IsEmitting = true;
        m_SpawnProgress = 0f;
    }

    public void StopEmission() => m_IsEmitting = false;

    void Update()
    {
        var deltaTime = Time.deltaTime;
        var travelDistance = entitySpeed * deltaTime;
        for (var i = m_Entities.Count - 1; i >= 0; i--)
        {
            var (entity, direction) = m_Entities[i];
            if (entity == null)
            {
                m_Entities.RemoveAt(i);
                continue;
            }

            entity.position += direction * travelDistance;
        }

        if (!m_IsEmitting || entityPrefab == null)
            return;

        m_SpawnProgress += entitiesPerSecond * deltaTime;
        while (m_SpawnProgress >= 1f)
        {
            m_SpawnProgress -= 1f;
            var angle = Random.Range(0f, 2f * Mathf.PI);
            var direction = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
            var entity = Instantiate(entityPrefab, transform.position, Quaternion.LookRotation(direction));
            m_Entities.Add((entity.transform, direction));
        }
    }
}
