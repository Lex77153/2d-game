using UnityEngine;

/// <summary>Общие настройки игры: звук, частота кадров, имя файла сохранения.</summary>
[CreateAssetMenu(fileName = "GameConfig", menuName = "Samurai/Game Config")]
public class GameConfig : ScriptableObject
{
    [Header("Производительность")]
    public int targetFrameRate = 60;

    [Header("Звук (баланс музыки и пауза настроены в микшере Resources/Audio/GameMix)")]
    public float defaultMasterVolume = 1f;
    public float defaultMusicVolume = 0.8f;
    public float defaultSfxVolume = 1f;

    [Header("Урон по умолчанию")]
    [Tooltip("Урон для вызова PlayerController.TakeDamage() без параметра")]
    public int defaultHitDamage = 1;

    [Header("Интерфейс")]
    public float levelIntroSeconds = 2.5f;

    [Header("Сохранение")]
    public string saveFileName = "save.json";
}
