using System;
using System.Drawing;
using System.Text; // Necesario para leer el título de la ventana
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace MacroTester1
{
    public partial class Form1 : Form
    {
        // === CONFIGURACIÓN CONFIRMADA ===
        // La macro solo funcionará si la ventana activa empieza con este texto.
        // Basado en tu captura de pantalla.
        string TEXTO_VENTANA = "Client Version";

        // === VARIABLES GLOBALES ===
        System.Windows.Forms.Timer macroTimer = new System.Windows.Forms.Timer();
        System.Windows.Forms.Timer debugTimer = new System.Windows.Forms.Timer();
        DateTime ultimaPocion = DateTime.MinValue;

        // API Windows (Hotkeys)
        [DllImport("user32.dll")]
        public static extern bool RegisterHotKey(IntPtr hWnd, int id, int fsModifiers, int vk);
        [DllImport("user32.dll")]
        public static extern bool UnregisterHotKey(IntPtr hWnd, int id);

        // API Windows (Ventanas)
        [DllImport("user32.dll")]
        private static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")]
        private static extern int GetWindowText(IntPtr hWnd, StringBuilder text, int count);

        const int MOD_CONTROL = 0x0002;
        const int ID_INICIAR = 1;
        const int ID_DETENER = 2;

        public Form1()
        {
            InitializeComponent();

            // Vinculación automática de botones (solución a tu error anterior)
            if (button1 != null) button1.Click += (s, e) => { IniciarMacro(); };
            if (button2 != null) button2.Click += (s, e) => { DetenerMacro(); };

            // Configuración del Timer de la Macro
            macroTimer.Interval = 150;
            macroTimer.Tick += MacroTimer_Tick;

            // Configuración del Timer de Debug (Barra de título)
            debugTimer.Interval = 100;
            debugTimer.Tick += DebugTimer_Tick;
            debugTimer.Start();
        }

        // --- 1. VERIFICAR SI ESTAMOS EN EL JUEGO ---
        private bool EsJuegoActivo()
        {
            try
            {
                IntPtr handle = GetForegroundWindow();
                if (handle == IntPtr.Zero) return false;

                const int nChars = 256;
                StringBuilder buff = new StringBuilder(nChars);

                if (GetWindowText(handle, buff, nChars) > 0)
                {
                    string titulo = buff.ToString();
                    // Verifica si el título contiene "Client Version"
                    return titulo.Contains(TEXTO_VENTANA);
                }
                return false;
            }
            catch
            {
                return false;
            }
        }

        // --- 2. DEBUG VISUAL (BARRA DE TÍTULO) ---
        private void DebugTimer_Tick(object sender, EventArgs e)
        {
            if (!macroTimer.Enabled)
            {
                // Muestra info útil solo cuando la macro está apagada
                IntPtr handle = GetForegroundWindow();
                StringBuilder buff = new StringBuilder(256);
                string titulo = "Escritorio/Otro";
                if (GetWindowText(handle, buff, 256) > 0) titulo = buff.ToString();

                Point cursor = Cursor.Position;
                bool detectaVida = BuscarRojoEnArea(cursor.X, cursor.Y);

                // Si lees "SI" en VIDA, es que las coordenadas están bien
                this.Text = $"VENTANA: [{titulo}] | VIDA: {(detectaVida ? "SI" : "NO")}";
            }
        }

        // --- 3. BUCLE PRINCIPAL DE LA MACRO ---
        private void MacroTimer_Tick(object sender, EventArgs e)
        {
            // PASO 1: Seguridad (Si no estás en el juego, no hacer nada)
            if (!EsJuegoActivo()) return;

            // PASO 2: Lootear siempre (Tecla 4)
            SendKeys.Send("4");

            // PASO 3: Verificar Mana (Tecla F6)
            RevisarMana();

            // PASO 4: Combate
            // Coordenadas fijas de la barra de Syakamon
            int targetX = 831;
            int targetY = 56;

            if (BuscarRojoEnArea(targetX, targetY))
            {
                // Si hay rojo -> EL ENEMIGO ESTÁ VIVO -> ATACAR
                SendKeys.Send("1");
            }
            else
            {
                // Si no hay rojo -> EL ENEMIGO MURIÓ -> BUSCAR OTRO
                BuscarNuevoEnemigo();
            }
        }

        private void BuscarNuevoEnemigo()
        {
            macroTimer.Stop(); // Pausa momentánea

            SendKeys.Send("{TAB}"); // Buscar siguiente
            System.Threading.Thread.Sleep(250); // Esperar interfaz

            // Verificar si el TAB seleccionó algo (apareció rojo)
            if (BuscarRojoEnArea(831, 56))
            {
                SendKeys.Send("1"); // Atacar
            }

            System.Threading.Thread.Sleep(300); // Pausa antes de retomar vigilancia
            macroTimer.Start();
        }

        private void RevisarMana()
        {
            // Coordenadas Mana: 105, 66
            Color pixel = GetPixelColor(105, 66);

            // Si el canal Azul es bajo (< 200), necesitamos poción
            if (pixel.B < 200)
            {
                // Cooldown de 3 segundos
                if ((DateTime.Now - ultimaPocion).TotalSeconds > 3)
                {
                    SendKeys.Send("{F6}");
                    ultimaPocion = DateTime.Now;
                }
            }
        }

        // --- FUNCIONES TÉCNICAS (COLORES Y BUSQUEDA) ---
        private bool BuscarRojoEnArea(int centroX, int centroY)
        {
            // Busca en un área de 8x8 píxeles por si la barra se mueve un poco
            int rango = 4;
            using (Bitmap bmp = new Bitmap(rango * 2, rango * 2))
            {
                using (Graphics g = Graphics.FromImage(bmp))
                {
                    g.CopyFromScreen(centroX - rango, centroY - rango, 0, 0, bmp.Size);
                }
                for (int x = 0; x < bmp.Width; x++)
                {
                    for (int y = 0; y < bmp.Height; y++)
                    {
                        Color c = bmp.GetPixel(x, y);
                        // Lógica de color ajustada a tu captura (Rojo > 100 y dominante)
                        if (c.R > 100 && c.R > c.G + 20 && c.R > c.B + 20) return true;
                    }
                }
            }
            return false;
        }

        private Color GetPixelColor(int x, int y)
        {
            using (Bitmap bitmap = new Bitmap(1, 1))
            {
                using (Graphics g = Graphics.FromImage(bitmap)) { g.CopyFromScreen(x, y, 0, 0, new Size(1, 1)); }
                return bitmap.GetPixel(0, 0);
            }
        }

        // --- CONTROLES DE INICIO/PARADA ---
        private void IniciarMacro() { if (!macroTimer.Enabled) { macroTimer.Start(); this.Text = "MACRO: ACTIVA"; } }
        private void DetenerMacro() { if (macroTimer.Enabled) { macroTimer.Stop(); this.Text = "MACRO: DETENIDA"; } }

        // --- HOTKEYS Y EVENTOS ---
        private void Form1_Load(object sender, EventArgs e)
        {
            RegisterHotKey(this.Handle, ID_INICIAR, MOD_CONTROL, 0x37); // Ctrl + 7
            RegisterHotKey(this.Handle, ID_DETENER, MOD_CONTROL, 0x38); // Ctrl + 8
        }
        private void Form1_FormClosing(object sender, FormClosingEventArgs e)
        {
            UnregisterHotKey(this.Handle, ID_INICIAR);
            UnregisterHotKey(this.Handle, ID_DETENER);
        }
        protected override void WndProc(ref Message m)
        {
            if (m.Msg == 0x0312)
            {
                int id = m.WParam.ToInt32();
                if (id == ID_INICIAR) IniciarMacro();
                else if (id == ID_DETENER) DetenerMacro();
            }
            base.WndProc(ref m);
        }
    }
}