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

    public AugmentType AugmentType => augmentType;
    public GameObject CardUIPrefab => cardUIPrefab;
}
