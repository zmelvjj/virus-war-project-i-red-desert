using UnityEngine;
using System.Collections.Generic;

public class AnimatorControl : MonoBehaviour
{
    [SerializeField] private Animator anime;
    [SerializeField] private List<GameObject> rigidObjects = new List<GameObject>();
    [SerializeField] private List<GameObject> animeObjects = new List<GameObject>();

    void Awake()
    {
        anime = GetComponent<Animator>();
        anime.applyRootMotion = true;
    }


    public void GetReady()
    {
        anime.applyRootMotion = false;
        if(GetComponent<MonsterNavMeshMovement>() != null)
            GetComponent<MonsterNavMeshMovement>().enabled = false;

        foreach (GameObject item in rigidObjects)
        {
            if (!OwnsObject(item)) continue;
            
            item.AddComponent<Rigidbody>();
        }

        foreach (GameObject item in animeObjects)
        {
            if (!OwnsObject(item) || item.GetComponent<Animator>() == null) continue;
            
            item.GetComponent<Animator>().enabled = false;
        }
    }

    public void AnimeOn()
    {
        foreach (GameObject item in animeObjects)
        {
            if (!OwnsObject(item) || item.GetComponent<Animator>() == null) continue;

            Animator anime = item.GetComponent<Animator>();
            
            anime.enabled = true;
            AnimatorStateInfo stateInfo = anime.GetCurrentAnimatorStateInfo(0);

            anime.Play(stateInfo.fullPathHash, 0, 0f);
        }
    }

    public void AnimeOff()
    {
        foreach (GameObject item in animeObjects)
        {
            if (!OwnsObject(item) || item.GetComponent<Animator>() == null) continue;
            
            item.GetComponent<Animator>().enabled = false;
        }
    }

    public void Dest()
    {
        Destroy(gameObject);
    }

    bool OwnsObject(GameObject item) => item != null && item.transform.IsChildOf(transform);
}
