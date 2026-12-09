using UnityEngine;

/// <summary>Remembers the English key of a text, so it can be re-translated when the language changes.</summary>
[DisallowMultipleComponent]
public class LocalizedText : MonoBehaviour
{
    public string key;
}
