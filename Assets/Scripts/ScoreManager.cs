using UnityEngine;
using TMPro;
using static PilloRhythmGame;

namespace Assets.Scripts
{
    public class ScoreManager : MonoBehaviour
    {

        [Header("References")]
        [SerializeField] private ComboManager comboManager;
        [SerializeField] private TMP_Text scoreText;

        [Header ("Values")]
        private int multiplierValue;
        private int totalScore; 
        private int score = 0;  // Calculated Score
        private int hitPoints = 100; // Base Score
        

        void Update()
        {
            scoreText.text = totalScore.ToString();
            multiplierValue = comboManager.multiplierValue;
           
        }

        // Define states, needs to be defined later based on the preffered score system (stars, points system, etc.)
        // Define new events? UI changes, needs to be debated.

        // Updates the score on hit -> Is handled in the main file (PilloRhythmGame.cs)
        public void UpdateScore()
        {

            totalScore += hitPoints * multiplierValue;
        }

        public int GetScore() => totalScore;

        // Function to determine end score based on states (again, stars, etc.)
    }
}