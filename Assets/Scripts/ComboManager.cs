using TMPro;
using UnityEngine;

public class ComboManager : MonoBehaviour
{
    [Header("UI References")]
    [SerializeField] private TMP_Text multiplierText;
    [SerializeField] private TMP_Text counterText;

    [Header("References")]
    [SerializeField] private UISpritesAnimation spritesAnimation;

    [Header("Values")]
    public int counterValue = 0;
    public int multiplierValue = 1;

    private void Start()
    {
        UpdateUI();
    }

    public void OnHit()
    {
        counterValue++;

        int nextMultiplier;
        if (counterValue >= 100)
            nextMultiplier = 4;
        else if (counterValue >= 60)
            nextMultiplier = 3;
        else if (counterValue >= 5)
            nextMultiplier = 2;
        else
            nextMultiplier = 1;

        bool multiplierIncreased = nextMultiplier > multiplierValue;
        multiplierValue = nextMultiplier;

        if (multiplierIncreased)
            spritesAnimation.MultiplierPop();
        else
            spritesAnimation.Squeeze();

        UpdateUI();
    }

    public void OnMiss()
    {
        counterValue = 0;
        multiplierValue = 1;

        spritesAnimation.CancelMultiplierPop();
        UpdateUI();
    }

    private void UpdateUI()
    {
        multiplierText.text = $"x{multiplierValue}";
        counterText.text = counterValue.ToString();

    }
}