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
    [SerializeField] string augmentName;
    [SerializeField] GameObject cardUIPrefab;
    [SerializeField] Sprite level1CardImage;
    [SerializeField] Sprite level2CardImage;
    [SerializeField] Sprite level3CardImage;
    [SerializeField, TextArea] string level1Description;
    [SerializeField, TextArea] string level2Description;
    [SerializeField, TextArea] string level3Description;

    public AugmentType AugmentType => augmentType;
    public string AugmentName => augmentName;
    public GameObject CardUIPrefab => cardUIPrefab;

    public Sprite GetCardImage(int level) => level switch
    {
        1 => level1CardImage,
        2 => level2CardImage,
        3 => level3CardImage,
        _ => null
    };

    public string GetDescription(int level) => level switch
    {
        1 => level1Description,
        2 => level2Description,
        3 => level3Description,
        _ => string.Empty
    };
}
