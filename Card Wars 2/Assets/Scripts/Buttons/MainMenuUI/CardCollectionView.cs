using System.Linq;
using CardScripts.CardData;
using CardScripts.CardStats_Folder;
using UnityEngine;

public class CardCollectionView : MonoBehaviour
{
    [SerializeField] private GameObject cardGroup;   // object with the GridLayoutGroup

    [Header("Card prefabs (the ones MasterDeck uses, or display-only variants of them)")]
    [SerializeField] private GameObject creatureCard;
    [SerializeField] private GameObject buildingCard;
    [SerializeField] private GameObject spellCard;
    [SerializeField] private GameObject charmCard;
    [SerializeField] private GameObject runeCard;

    private readonly string cardSOLeafFolderName = "CardSOs";

    private void Start()
    {
        if (cardGroup == null)
        {
            Debug.LogError("Card Group null - Set in Inspector");
            return;
        }

        // PopulateWithAllCards();
    }

    private void PopulateWithAllCards()
    {
        CardDataSO[] allCards = Resources.LoadAll<CardDataSO>(cardSOLeafFolderName);

        if (allCards.Length == 0)
        {
            Debug.LogError($"No cards found in Resources/{cardSOLeafFolderName}!");
            return;
        }

        foreach (CardDataSO data in allCards.OrderBy(card => card.cardName))
        {
            GameObject prefab = PrefabFor(data);
            if (prefab == null)
            {
                Debug.LogError($"No prefab set for {data.name} ({data.GetType().Name})");
                continue;
            }

            GameObject card = Instantiate(prefab, cardGroup.transform, worldPositionStays: false);
            card.name = data.cardName;

            // not spawned, so no server involved: apply the data locally only
            card.GetComponent<CardStats>().SetAndApplyCardData(data, serverCall: false);
        }
    }

    private GameObject PrefabFor(CardDataSO data) => data switch
    {
        CreatureDataSO => creatureCard,
        BuildingDataSO => buildingCard,
        SpellDataSO => spellCard,
        CharmDataSO => charmCard,
        RuneDataSO => runeCard,
        _ => null
    };
}