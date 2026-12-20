using System.Collections;
using UnityEngine;

// Scanner a tickets pose sur le comptoir. Regarder + F avec un ticket en main = verifier et encaisser.
public class TicketScanner : Interactable
{
    public Transform slotPoint;      // ou le ticket vient se poser
    public Renderer laser;           // fenetre rouge du scanner
    public Transform screenAnchor;   // centre de l'ecran (face au client)

    TextMesh screenText;
    Material laserMat;
    AudioSource audioSrc;
    AudioClip beep, winClip, loseClip;
    bool busy;

    void Awake()
    {
        if (laser != null)
        {
            laserMat = laser.material;
            SetLaser(0.4f);
        }
        if (screenAnchor != null)
        {
            GameObject go = new GameObject("TexteEcran");
            go.transform.SetParent(screenAnchor, false);
            go.transform.localPosition = new Vector3(0f, 0f, -0.002f);
            screenText = go.AddComponent<TextMesh>();
            Font f = HudText.GameFont;
            screenText.font = f;
            go.GetComponent<MeshRenderer>().sharedMaterial = f.material;
            screenText.anchor = TextAnchor.MiddleCenter;
            screenText.alignment = TextAlignment.Center;
            screenText.characterSize = 0.0045f;
            screenText.fontSize = 64;
            ShowIdle();
        }
        audioSrc = gameObject.AddComponent<AudioSource>();
        audioSrc.spatialBlend = 0.8f;
        audioSrc.playOnAwake = false;
        beep = Tone(1800f, 0.12f, 0.4f);
        winClip = Arpeggio(new[] { 880f, 1100f, 1320f, 1760f }, 0.11f);
        loseClip = Arpeggio(new[] { 330f, 220f }, 0.22f);
    }

    public override string Prompt()
    {
        ScratchTicket st = ScratchTicket.Instance;
        if (busy || st == null) return null;
        if (!st.IsHolding) return "VERIFIE TON TICKET ICI (ACHETE UN TICKET D'ABORD)";
        return "SCANNER LE TICKET";
    }

    public override void Interact()
    {
        ScratchTicket st = ScratchTicket.Instance;
        if (busy || st == null || !st.IsHolding) return;
        st.ScanAt(this);
    }

    public Transform SlotPoint => slotPoint != null ? slotPoint : transform;

    // Appele par le ticket une fois pose sur le scanner
    public IEnumerator ScanRoutine(int prize)
    {
        busy = true;
        Show("SCAN...", new Color(0.3f, 1f, 1f));
        for (int i = 0; i < 3; i++)
        {
            SetLaser(3f);
            audioSrc.PlayOneShot(beep);
            yield return new WaitForSeconds(0.14f);
            SetLaser(0.6f);
            yield return new WaitForSeconds(0.12f);
        }
        if (prize > 0)
        {
            Show("GAGNE !\n" + prize + " $", new Color(0.5f, 1f, 0.3f));
            audioSrc.PlayOneShot(winClip);
        }
        else
        {
            Show("PERDU\nRETENTE TA CHANCE", new Color(1f, 0.35f, 0.3f));
            audioSrc.PlayOneShot(loseClip);
        }
        yield return new WaitForSeconds(0.5f);
        busy = false;
        StartCoroutine(BackToIdle());
    }

    IEnumerator BackToIdle()
    {
        yield return new WaitForSeconds(3f);
        if (!busy) ShowIdle();
    }

    void ShowIdle() { Show("AS-TU GAGNE ?\nSCANNE TON TICKET", new Color(0.3f, 1f, 1f)); }

    void Show(string text, Color c)
    {
        if (screenText == null) return;
        screenText.text = text;
        screenText.color = c;
    }

    void SetLaser(float intensity)
    {
        if (laserMat == null) return;
        laserMat.EnableKeyword("_EMISSION");
        laserMat.SetColor("_EmissionColor", new Color(1f, 0.05f, 0.05f) * intensity);
    }

    static AudioClip Tone(float freq, float dur, float vol)
    {
        int rate = 44100;
        int n = Mathf.CeilToInt(rate * dur);
        float[] d = new float[n];
        for (int i = 0; i < n; i++)
        {
            float env = Mathf.Min(1f, i / 200f) * Mathf.Min(1f, (n - i) / 400f);
            d[i] = Mathf.Sign(Mathf.Sin(2f * Mathf.PI * freq * i / rate)) * vol * 0.5f * env;
        }
        AudioClip c = AudioClip.Create("Bip", n, 1, rate, false);
        c.SetData(d, 0);
        return c;
    }

    static AudioClip Arpeggio(float[] freqs, float step)
    {
        int rate = 44100;
        int per = Mathf.CeilToInt(rate * step);
        float[] d = new float[per * freqs.Length];
        for (int k = 0; k < freqs.Length; k++)
            for (int i = 0; i < per; i++)
            {
                float env = Mathf.Min(1f, i / 150f) * Mathf.Min(1f, (per - i) / 600f);
                d[k * per + i] = Mathf.Sin(2f * Mathf.PI * freqs[k] * i / rate) * 0.35f * env;
            }
        AudioClip c = AudioClip.Create("Melodie", d.Length, 1, rate, false);
        c.SetData(d, 0);
        return c;
    }
}
