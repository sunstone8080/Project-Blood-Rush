using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;

public class DialogueUiManager : MonoBehaviour
{
    private PlayerMovement playerMovement;
    public TMP_Text nameText;
    public TMP_Text dialogueText;
    public GameObject dialogueBox;

    private Queue<string> names = new Queue<string>();
    private Queue<string> sentences = new Queue<string>();

    [SerializeField] private float typingSpeed = 0.02f;

    private Coroutine typingCoroutine;
    private bool isTyping = false;
    private string currentSentence;

    private bool _isDialogueActive = false;

    private InputHandler _inputHandler;

    // ===== DRINK SYSTEM =====
    private bool waitingForDrink = false;
    private string requestedDrink = "";

    private Queue<string> goodReactions = new Queue<string>();
    private Queue<string> badReactions = new Queue<string>();
    private Queue<string> wrongReactions = new Queue<string>();

    private List<string> ingredientList = new List<string>();

    [Header("Ingredient List Text")]
    public TMP_Text drinkTitleText;
    public TMP_Text listText;
    [SerializeField] private GameObject notepadUi;

    public bool IsWaitingForDrink() => waitingForDrink;
    public bool IsDialogueActive() => _isDialogueActive;

    void Start()
    {
        _inputHandler = FindObjectOfType<InputHandler>();
        dialogueBox.SetActive(false);

        playerMovement = FindObjectOfType<PlayerMovement>();

        if (CocktailSystem.Instance != null)
        {
            CocktailSystem.Instance.OnDrinkSubmitted += OnDrinkSubmitted;
        }
    }

    void Update()
    {
        if (!_isDialogueActive) return;

        if (_inputHandler != null && Input.GetMouseButtonDown(0))
        {
            DisplayNextLine();
        }
    }

    // Initializes dialogue system from the bar trigger, reading the dialogue text file and parsing it into lines for display
    public void StartDialogue(TextAsset dialogue)
    {
        _isDialogueActive = true;
        dialogueBox.SetActive(true);
        notepadUi.SetActive(false);

        names.Clear();
        sentences.Clear();
        goodReactions.Clear();
        badReactions.Clear();
        wrongReactions.Clear();

        string[] lines = dialogue.text.Split('\n');

        bool inReactions = false;

        // Parse the dialogue lines, prepare the appropriate queues
        foreach (string raw in lines)
        {
            string line = raw.Trim();
            if (string.IsNullOrEmpty(line)) continue;

            if (line.StartsWith("Drink Order:"))
            {
                requestedDrink = line.Replace("Drink Order:", "").Trim();

                names.Enqueue("SYSTEM");
                sentences.Enqueue("[REQUEST_TRIGGER]");
                continue;
            }

            if (line.StartsWith("Reactions"))
            {
                inReactions = true;
                continue;
            }

            if (inReactions)
            {
                if (line.StartsWith("Good:"))
                    goodReactions.Enqueue(line.Replace("Good:", "").Trim());
                else if (line.StartsWith("Bad:"))
                    badReactions.Enqueue(line.Replace("Bad:", "").Trim());
                else if (line.StartsWith("Wrong:"))
                    wrongReactions.Enqueue(line.Replace("Wrong:", "").Trim());
                continue;
            }

            string[] parts = line.Split(':');

            if (parts.Length == 2)
            {
                names.Enqueue(parts[0].Trim());
                sentences.Enqueue(parts[1].Trim());
            }
        }

        DisplayNextLine();
    }

    // Displays line by dequeueing the next line from the queue, or ends dialogue if no lines remain
    public void DisplayNextLine()
    {
        if (isTyping)
        {
            Skip();
            return;
        }

        if (sentences.Count == 0)
        {
            EndDialogue();
            return;
        }

        nameText.text = names.Dequeue();
        currentSentence = sentences.Dequeue();

        if (currentSentence == "[REQUEST_TRIGGER]")
        {
            waitingForDrink = true;
            InitializeIngredientList();

            
            DisplayNextLine(); 
            return;
        }

        typingCoroutine = StartCoroutine(TypeSentence(currentSentence));
    }

    // Coroutine to type out the sentence letter by letter
    IEnumerator TypeSentence(string sentence)
    {
        isTyping = true;
        dialogueText.text = "";

        foreach (char letter in sentence)
        {
            dialogueText.text += letter;
            yield return new WaitForSeconds(typingSpeed);
        }

        isTyping = false;
    }

    // Called when a drink is submitted, checks if it matches the requested drink and shows appropriate reaction
    void OnDrinkSubmitted(string drinkName)
    {
        if (!waitingForDrink) return;

        waitingForDrink = false;

        notepadUi.SetActive(false);

        string normalizedInput = Normalize(drinkName);
        string normalizedTarget = Normalize(requestedDrink);

        if (normalizedInput == normalizedTarget)
        {
            ShowReaction(goodReactions);
        }
        else if (drinkName == "Unknown Drink")
        {
            ShowReaction(badReactions);
        }
        else
        {
            ShowReaction(wrongReactions);
        }
    }

    // Displays the reaction lines based on the result of the drink submission
    void ShowReaction(Queue<string> reactionLines)
    {
        names.Clear();
        sentences.Clear();

        dialogueBox.SetActive(true);
        _isDialogueActive = true;

        foreach (string line in reactionLines)
        {
            string[] parts = line.Split(':');
            if (parts.Length == 2)
            {
                names.Enqueue(parts[0].Trim());
                sentences.Enqueue(parts[1].Trim());
            }
            else
            {
                // fallback
                names.Enqueue("???");
                sentences.Enqueue(line.Trim());
            }
        }

        DisplayNextLine();
    }

    // Ends the dialogue, hides the dialogue box, and returns control to the player
    public void EndDialogue()
    {
        _isDialogueActive = false;
        dialogueBox.SetActive(false);
        if (waitingForDrink) notepadUi.SetActive(true);


        if (playerMovement != null)
        {
            playerMovement.ExitBarState();
        }
    }

    public bool IsTyping() => isTyping;

    // Skips the typing effect and immediately displays the full sentence on player input
    public void Skip()
    {
        if (isTyping)
        {
            if (typingCoroutine != null)
            {
                StopCoroutine(typingCoroutine);
                typingCoroutine = null;
            }

            dialogueText.text = currentSentence;
            isTyping = false;
        }
    }

    private string Normalize(string s)
    {
        return s.Replace(" ", "").ToLower();
    }

    // puts the drink ingredients on the notepad UI
    public void InitializeIngredientList()
    {
        if(requestedDrink != "" && waitingForDrink)
        {
            ingredientList = CocktailSystem.Instance.GetRecipe(requestedDrink);
            //notepadUi.SetActive(true);
            drinkTitleText.text = requestedDrink;
            listText.text = "";
            foreach (string ingredient in ingredientList)
            {
                listText.text += "\u2022 " + ingredient + "\n";
            }
        }
    }

}