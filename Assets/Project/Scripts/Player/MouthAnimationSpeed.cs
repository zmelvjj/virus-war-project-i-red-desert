using UnityEngine;

public class MouthAnimationSpeed : MonoBehaviour
{
    [SerializeField] private PlayerStats stat;
    [SerializeField] private Animator anime;

    private float preSpeed = 1.5f, speed = 1.5f;

    void Update()
    {
        if (GameFlowManager.IsPaused)
            return;

        if(anime != null)
        {
            speed = stat.AttackSpeed;
            anime.speed = 1.6f * speed;

            if(speed != preSpeed)
            {
                preSpeed = speed;
                anime.Rebind();
                anime.Update(0f);
            }
        }
    }
}
