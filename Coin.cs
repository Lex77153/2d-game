using UnityEngine;

public class Coin : MonoBehaviour
{
    [Header("Звук")]
    public AudioClip coinSound;

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision.CompareTag("Player"))
        {
            if (CoinManager.instance != null)
            {
                CoinManager.instance.AddCoin(GameData.Items.coinValue);
            }

            // Проигрываем звук в точке монетки перед её уничтожением
            GameAudio.PlayPitched(coinSound, "stack-of-coins", 1f);   // монеты подряд звучат чуть по-разному

            Destroy(gameObject);
        }
    }
}