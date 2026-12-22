using UnityEngine;
using UnityEngine.UI;

// Petits objectifs qui guident le joueur au debut (on ne se perd plus) :
// un seul objectif a la fois en haut a gauche, coche automatiquement, recompense a la cle.
public class Objectives : MonoBehaviour
{
    class Step
    {
        public string text;
        public float reward;
        public System.Func<bool> done;
    }

    Step[] steps;
    int index;
    Text title, line;
    float flash;
    float startBank, startMoney;

    const string Key = "bjg_objectif";

    void Awake()
    {
        steps = new[]
        {
            new Step { text = "Achete un ticket : clic sur la vitrine du comptoir", reward = 0f, done = () => ScratchTicket.Instance != null && ScratchTicket.Instance.IsHolding },
            new Step { text = "Gratte-le : maintiens le clic (ou le doigt) dessus", reward = 0f, done = () => ScratchTicket.Instance != null && ScratchTicket.Instance.Revealed },
            new Step { text = "Scanne-le : appuie sur F pres du comptoir", reward = 2f, done = () => ScratchTicket.Instance != null && !ScratchTicket.Instance.IsHolding },
            new Step { text = "Achete une boisson energisante au frigo et bois-la (clic droit) : coeur au-dessus de 110", reward = 2f, done = () => HeartRate.Instance != null && HeartRate.Instance.Bpm > 110f },
            new Step { text = "Calme-toi : maintiens R (bouton RESPIRER) pour respirer", reward = 1f, done = () => HeartRate.Instance != null && HeartRate.Instance.Breathing },
            new Step { text = "Mets de l'argent a l'abri : maintiens le clic sur l'ATM pres de l'entree", reward = 3f, done = () => Wallet.Instance != null && Wallet.Instance.Bank > startBank + 0.5f },
            new Step { text = "Parle a un client (F devant lui)", reward = 1f, done = () => talkedToCustomer },
            new Step { text = "Demande du boulot au vendeur (F sur lui)", reward = 2f, done = () => JobManager.Instance != null && JobManager.Instance.Current != JobManager.Job.None },
        };
        index = PlayerPrefs.GetInt(Key, 0);
        BuildHud();
    }

    public static bool talkedToCustomer;

    void Start()
    {
        if (Wallet.Instance != null) { startBank = Wallet.Instance.Bank; startMoney = Wallet.Instance.Money; }
    }

    void Update()
    {
        if (index >= steps.Length) { title.text = ""; line.text = ""; return; }
        Step s = steps[index];
        if (s.done())
        {
            if (s.reward > 0f && Wallet.Instance != null) Wallet.Instance.Add(s.reward);
            if (Inventory.Instance != null) Inventory.Instance.Message("OBJECTIF REUSSI" + (s.reward > 0f ? "  +" + s.reward.ToString("0") + " $" : ""));
            index++;
            PlayerPrefs.SetInt(Key, index);
            flash = 1f;
            if (Wallet.Instance != null) startBank = Wallet.Instance.Bank;
            return;
        }
        flash = Mathf.MoveTowards(flash, 0f, Time.deltaTime);
        title.text = "OBJECTIF " + (index + 1) + "/" + steps.Length;
        line.text = s.text;
        line.color = Color.Lerp(Color.white, new Color(0.55f, 1f, 0.3f), flash);
    }

    void BuildHud()
    {
        GameObject hud = new GameObject("HUD_Objectifs", typeof(Canvas), typeof(CanvasScaler));
        hud.transform.SetParent(transform, false);
        Canvas c = hud.GetComponent<Canvas>();
        c.renderMode = RenderMode.ScreenSpaceOverlay;
        c.sortingOrder = 41;
        CanvasScaler sc = hud.GetComponent<CanvasScaler>();
        sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        sc.referenceResolution = new Vector2(1920f, 1080f);
        sc.matchWidthOrHeight = 0.5f;
        title = HudText.Make(hud.transform, "TitreObjectif", 28, new Vector2(0f, 1f), new Vector2(40f, -270f), TextAnchor.MiddleLeft, new Color(1f, 0.85f, 0.25f));
        line = HudText.Make(hud.transform, "Objectif", 32, new Vector2(0f, 1f), new Vector2(40f, -310f), TextAnchor.MiddleLeft, Color.white);
    }
}
