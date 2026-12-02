using UnityEngine;

public enum AugmentType
{
    DistanceBonus = 0,
    MouthPattern = 1,
    InfectionArea = 2
}

[CreateAssetMenu(fileName = "AugmentDefinition", menuName = "Augments/Augment Definition")]
public sealed class AugmentDefinition : ScriptableObject
{
    [SerializeField] AugmentType augmentType;
    [SerializeField] GameObject cardUIPrefab;
    [SerializeField] Sprite level1CardImage;
    [SerializeField] Sprite level2CardImage;
    [SerializeField] Sprite level3CardImage;

    public AugmentType AugmentType => augmentType;
    public GameObject CardUIPrefab => cardUIPrefab;

    public Sprite GetCardImage(int level) => level switch
    {
        1 => level1CardImage,
        2 => level2CardImage,
        3 => level3CardImage,
        _ => null
    };
}
