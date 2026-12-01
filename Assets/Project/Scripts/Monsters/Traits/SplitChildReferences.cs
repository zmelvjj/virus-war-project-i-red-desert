using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(SplitMonsterTrait))]
public sealed class SplitChildReferences : MonoBehaviour
{
    [SerializeField] GameObject first;
    [SerializeField] GameObject second;

    internal GameObject First => first;
    internal GameObject Second => second;
}
