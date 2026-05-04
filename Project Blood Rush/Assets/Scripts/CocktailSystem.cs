using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;

public class CocktailSystem : MonoBehaviour
{
    public event System.Action<string> OnDrinkSubmitted;
    public event System.Action<string> OnIngredientAdded;
    public static CocktailSystem Instance { get; private set; }

    [Header("Held Position")]
    private Vector3 holdLocalPosition = new Vector3(0.85f, -0.35f, 1f);

    [Header("Cocktail Prefabs")]
    public GameObject eyeballitiPrefab;
    public GameObject cranialPrefab;
    public GameObject fingerFloatPrefab;
    public GameObject darkGrowlyPrefab;
    public GameObject unknownCocktailPrefab;

    private List<string> currentDrink = new List<string>();
    private bool drinkCompleted = false;

    private Dictionary<string, List<string>> recipes = new Dictionary<string, List<string>>()
    {
        { "Eyeballiti", new List<string> { "Eyeballs", "Bloodtonic", "Syrup" } },
        { "Cranial Cocktail", new List<string> { "Brain", "Syrup", "Bloodtonic", "Orange" } },
        { "Finger Float", new List<string> { "Fingers", "Tears", "Fawnka" } },
        { "Dark ’n Stormy", new List<string> { "Moonrocks", "Tears", "Fawnka", "Orange" } }
    };

    private void Awake()
    {
        if (Instance == null)
            Instance = this;
        else
            Destroy(gameObject);
    }

    public List<string> GetRecipe(string drinkName)
    {
        if (Instance == null)
        {
            Debug.LogError("CocktailSystem instance not found!");
            return null;
        }

        return recipes[drinkName];
    }

    public void StartNewDrink(string baseIngredient)
    {
        currentDrink.Clear();
        currentDrink.Add(Normalize(baseIngredient));
        drinkCompleted = false;
        OnIngredientAdded?.Invoke(baseIngredient);
    }

    public void AddIngredient(string ingredientName)
    {
        if (drinkCompleted) return;

        if (currentDrink.Count == 0)
        {
            GameManager.Instance.SetPrompt("Start with a Key Ingredient first!", 1);
            return;
        }

        currentDrink.Add(Normalize(ingredientName));

        OnIngredientAdded?.Invoke(ingredientName);

        StartCoroutine(EvaluateAfterFrame());
    }   

    private IEnumerator EvaluateAfterFrame()
    {
        yield return null;

        if (drinkCompleted) yield break;

        string match = GetMatchedRecipe();

        if (match != null)
        {
            Debug.Log("MATCH FOUND: " + match);

            drinkCompleted = true;

            ReplaceHeldCocktail(match);
        }
    }

    public void SubmitDrink()
    {
        string result = GetMatchedRecipe();
        if (result == null) result = "Unknown Drink";

        Debug.Log("Submitted: " + result);

        OnDrinkSubmitted?.Invoke(result);

        ResetDrink();

        currentDrink.Clear();
        drinkCompleted = false;
    }

    private void ReplaceHeldCocktail(string recipeName)
    {
        GameObject prefab = GetPrefab(recipeName);

        if (prefab == null)
        {
            Debug.LogWarning("No prefab for: " + recipeName);
            return;
        }

        SelectableObject.ReplaceHeldItem(prefab, holdLocalPosition);
    }

    private GameObject GetPrefab(string recipe)
    {
        switch (recipe)
        {
            case "Eyeballiti": return eyeballitiPrefab;
            case "Cranial Cocktail": return cranialPrefab;
            case "Finger Float": return fingerFloatPrefab;
            case "Dark & Growly": return darkGrowlyPrefab;
            default: return unknownCocktailPrefab;
        }
    }

    public void ResetDrink()
    {
        Debug.Log("ResetDrink called");

        currentDrink.Clear();
        drinkCompleted = false;

        SelectableObject.ClearHeldItem();
    }

    private string GetMatchedRecipe()
    {
        foreach (var recipe in recipes)
        {
            if (Matches(recipe.Value))
                return recipe.Key;
        }

        return null;
    }

    private bool Matches(List<string> recipe)
    {
        if (recipe.Count != currentDrink.Count)
            return false;

        List<string> temp = new List<string>(currentDrink);

        foreach (string r in recipe)
        {
            if (!temp.Remove(Normalize(r)))
                return false;
        }

        return true;
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.R))
        {
            ResetDrink();
        }
    }

    private string Normalize(string s)
    {
        return s.Replace(" ", "").ToLower();
    }
}