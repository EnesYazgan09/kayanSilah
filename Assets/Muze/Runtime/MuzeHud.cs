using UnityEngine;

namespace Muze
{
    public sealed class MuzeHud : MonoBehaviour
    {
        public MuzeShooter shooter;
        public MuzeMotor motor;
        GUIStyle title, small, large, right;
        Texture2D scopeMask;
        bool showControls;
        readonly Color ink = new Color(.025f, .08f, .10f, .85f);
        readonly Color accent = new Color(.57f, .95f, .71f);
        void Update() { if (MuzeInput.Pressed(UnityEngine.InputSystem.Key.F1)) showControls = !showControls; }
        void OnGUI()
        {
            if (!shooter || !shooter.Current) return;
            float scale = Screen.height / 900f;
            GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(scale, scale, 1));
            float w = Screen.width / scale, h = 900;
            if (title == null)
            {
                title = new GUIStyle(GUI.skin.label) { fontSize = 24, fontStyle = FontStyle.Bold };
                small = new GUIStyle(GUI.skin.label) { fontSize = 15 };
                large = new GUIStyle(GUI.skin.label) { fontSize = 43, fontStyle = FontStyle.Bold };
                right = new GUIStyle(small) { alignment = TextAnchor.MiddleRight };
            }
            if (motor.KnockedOut)
            {
                Panel(new Rect(w * .5f - 190, 70, 380, 100)); GUI.color = Color.white;
                GUI.Label(new Rect(w * .5f - 165, 82, 330, 36), "BAYILDIN", title);
                GUI.Label(new Rect(w * .5f - 165, 128, 340, 30), "Birazdan kalkacaksın. BACKSPACE: hemen kalk", small);
                GUI.matrix = Matrix4x4.identity; GUI.color = Color.white; return;
            }
            if (!shooter.ScopeView)
            {
            Panel(new Rect(28, 28, 278, 82));
            GUI.color = accent; GUI.Label(new Rect(46, 39, 250, 34), "MÜZE / ATIŞ ALANI", title);
            GUI.color = Color.white; GUI.Label(new Rect(46, 76, 250, 25), "SERBEST ANTRENMAN", small);
            GUI.Label(new Rect(w - 275, 35, 245, 26), $"İSABET  {shooter.Hits}    /    HEDEF  {shooter.Kills}", right);
            Panel(new Rect(w - 310, h - 147, 282, 118));
            GUI.color = accent; GUI.Label(new Rect(w - 292, h - 137, 240, 28), $"0{shooter.Index + 1}   {shooter.Current.displayName}", title);
            GUI.color = Color.white; GUI.Label(new Rect(w - 292, h - 102, 135, 57), shooter.Ammo.ToString("00"), large);
            GUI.Label(new Rect(w - 190, h - 78, 145, 25), $"/ {shooter.Reserve}  YEDEK", small);
            if (shooter.Reloading)
            {
                GUI.Label(new Rect(w - 292, h - 53, 240, 25), "ŞARJÖR DEĞİŞİYOR…", small);
                GUI.color = accent; GUI.DrawTexture(new Rect(w - 292, h - 31, 246 * shooter.ReloadProgress, 3), Texture2D.whiteTexture);
            }
            GUI.color = Color.white;
            if (showControls)
            {
            Panel(new Rect(28, h - 115, 710, 86));
            GUI.Label(new Rect(44, h - 105, 640, 26), "WASD  Hareket     SHIFT  Koş     SPACE  Zıpla     CTRL / C  Eğil", small);
            GUI.Label(new Rect(44, h - 78, 640, 26), "SOL TIK  Ateş     SAĞ TIK  Nişan     R  Şarjör     1–5 / TEKER  Silah", small);
            GUI.color = accent;
            GUI.Label(new Rect(44, h - 52, 640, 25), "K  Bayılma     ESC  Fare     BACKSPACE  Başlangıç     F1  Yardımı kapat", small);
            }
            else
            {
                Panel(new Rect(28, h - 62, 385, 33)); GUI.color = Color.white;
                GUI.Label(new Rect(41, h - 60, 365, 27), "F1  Kontroller     ESC  Fareyi bırak", small);
            }
            }
            float x = w * .5f, y = h * .5f;
            if (shooter.ScopeView)
            {
                if (!scopeMask)
                {
                    scopeMask = new Texture2D(256, 256, TextureFormat.RGBA32, false);
                    var pixels = new Color[256 * 256];
                    for (int py = 0; py < 256; py++) for (int px = 0; px < 256; px++)
                    {
                        float radius = Vector2.Distance(new Vector2(px, py), new Vector2(127.5f, 127.5f));
                        pixels[py * 256 + px] = new Color(0, 0, 0, Mathf.Clamp01((radius - 123) * .7f));
                    }
                    scopeMask.SetPixels(pixels); scopeMask.Apply();
                }
                float side = Mathf.Min(w, h) * .94f, left = (w - side) * .5f, top = (h - side) * .5f;
                GUI.color = Color.black;
                GUI.DrawTexture(new Rect(0, 0, left, h), Texture2D.whiteTexture); GUI.DrawTexture(new Rect(left + side, 0, w - left - side, h), Texture2D.whiteTexture);
                GUI.DrawTexture(new Rect(left, 0, side, top), Texture2D.whiteTexture); GUI.DrawTexture(new Rect(left, top + side, side, h - top - side), Texture2D.whiteTexture);
                GUI.color = Color.white; GUI.DrawTexture(new Rect(left, top, side, side), scopeMask);
                GUI.color = Color.black;
                GUI.DrawTexture(new Rect(w * .5f - side * .4f, h * .5f - .8f, side * .8f, 1.6f), Texture2D.whiteTexture);
                GUI.DrawTexture(new Rect(w * .5f - .8f, h * .5f - side * .4f, 1.6f, side * .8f), Texture2D.whiteTexture);
                GUI.color = accent; GUI.DrawTexture(new Rect(w * .5f - 1.5f, h * .5f - 1.5f, 3, 3), Texture2D.whiteTexture);
                GUI.color = Color.white; GUI.Label(new Rect(28, h - 43, 280, 28), $"M107     {shooter.Ammo:00} / {shooter.Reserve}", small);
            }
            if (!shooter.Aiming)
            {
                GUI.color = Time.time < shooter.HitUntil ? accent : Color.white;
                float gap = 5 + motor.Speed * .6f;
                GUI.DrawTexture(new Rect(x - gap - 7, y - 1, 7, 2), Texture2D.whiteTexture);
                GUI.DrawTexture(new Rect(x + gap, y - 1, 7, 2), Texture2D.whiteTexture);
                GUI.DrawTexture(new Rect(x - 1, y - gap - 7, 2, 7), Texture2D.whiteTexture);
                GUI.DrawTexture(new Rect(x - 1, y + gap, 2, 7), Texture2D.whiteTexture);
            }
            if (Time.time < shooter.HitUntil)
            {
                float hx = x, hy = y;
                float age = Time.time - shooter.HitStarted;
                float alpha = Mathf.Clamp01((shooter.HitUntil - Time.time) / .12f);
                GUI.color = shooter.LastHitKilled ? new Color(1, .43f, .22f, alpha) : new Color(1, 1, .88f, alpha);
                float gap = 7 + Mathf.Exp(-age * 28) * 8;
                for (int i = 0; i < 4; i++)
                {
                    Matrix4x4 matrix = GUI.matrix;
                    GUI.matrix = matrix * Matrix4x4.Translate(new Vector3(hx, hy, 0)) *
                        Matrix4x4.Rotate(Quaternion.Euler(0, 0, 45 + 90 * i)) * Matrix4x4.Translate(new Vector3(-hx, -hy, 0));
                    GUI.DrawTexture(new Rect(hx + gap, hy - 1.5f, shooter.LastHitKilled ? 12 : 8, 3), Texture2D.whiteTexture);
                    GUI.matrix = matrix;
                }
                GUI.Label(new Rect(hx + 22, hy - 34 - age * 32, 130, 32), Mathf.CeilToInt(shooter.LastHitDamage).ToString(), title);
            }
            if (Time.time < shooter.MessageUntil)
            {
                GUI.color = accent; GUI.Label(new Rect(x - 100, y + 50, 280, 40), shooter.Message, title);
            }
            if (!motor.Captured)
            {
                Panel(new Rect(x - 190, y - 70, 380, 140)); GUI.color = Color.white;
                GUI.Label(new Rect(x - 165, y - 46, 330, 40), "DEVAM ETMEK İÇİN TIKLA", title);
                GUI.Label(new Rect(x - 165, y, 330, 35), "ESC ile fare kilidini açıp kapatabilirsin.", small);
            }
            GUI.color = Color.white; GUI.matrix = Matrix4x4.identity;
        }
        void Panel(Rect area) { GUI.color = ink; GUI.DrawTexture(area, Texture2D.whiteTexture); GUI.color = Color.white; }
        void OnDestroy() { if (scopeMask) Destroy(scopeMask); }
    }
}
