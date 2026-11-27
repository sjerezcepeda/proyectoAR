using UnityEngine;
using UnityEngine.InputSystem;
using TMPro;
using Vuforia;

public class GameManager : MonoBehaviour
{
    [Header("Referencias de UI")]
    public TextMeshProUGUI txtVida;
    public TextMeshProUGUI txtPuntos;
    public TextMeshProUGUI txtEstado;
    public GameObject btnReiniciar;
    public GameObject btnPocion;
    public GameObject btnBomba;

    [Header("Referencias Vuforia")]
    public ObserverBehaviour imageTarget;
    public BarcodeBehaviour barcode;

    [Header("Formas del Monstruo")]
    public GameObject[] formas; // 0: Esfera, 1: Cubo, 2: Cápsula

    private readonly string[] nombresFormas = { "Esfera", "Cubo", "Cápsula" };
    private readonly int[] danioPorForma = { 3, 5, 8 };
    private readonly float[] esperaPorForma = { 0f, 0.5f, 1.5f };

    private const int DANIO_BOMBA = 30;

    private int vida = 100;
    private int puntos = 0;
    private int formaSeleccionada = 0;
    private float tiempoPocion = 0f;
    private float cooldownAtaque = 0f;
    private bool marcadorDetectado = false;
    private bool pocionDisponible = false;
    private bool bombaDisponible = false;
    private string ultimoTextoCodigo = "";
    private float ultimaLectura = -10f;

    void Start()
    {
        if (imageTarget != null)
        {
            imageTarget.OnTargetStatusChanged += AlCambiarEstadoMarcador;
        }

        if (btnReiniciar != null) btnReiniciar.SetActive(false);
        if (btnPocion != null) btnPocion.SetActive(false);
        if (btnBomba != null) btnBomba.SetActive(false);

        ActualizarInterfaz();
        ActualizarVisibilidadMonstruo();
        txtEstado.text = "Selecciona una forma y enfoca la tarjeta";
    }

    private void AlCambiarEstadoMarcador(ObserverBehaviour observer, TargetStatus status)
    {
        marcadorDetectado = (status.Status == Status.TRACKED || status.Status == Status.EXTENDED_TRACKED);
        ActualizarVisibilidadMonstruo();

        if (vida > 0)
        {
            txtEstado.text = marcadorDetectado ? "¡Toca al monstruo para atacar!" : "Buscando tarjeta del monstruo...";
        }
    }

    public void SeleccionarForma(int indice)
    {
        formaSeleccionada = indice;
        ActualizarVisibilidadMonstruo();
        txtEstado.text = nombresFormas[indice] + ": daño " + danioPorForma[indice] + ", espera " + esperaPorForma[indice] + " s";
    }

    private void ActualizarVisibilidadMonstruo()
    {
        if (formas == null) return;

        for (int i = 0; i < formas.Length; i++)
        {
            if (formas[i] != null)
            {
                formas[i].SetActive(marcadorDetectado && (i == formaSeleccionada) && (vida > 0));
            }
        }
    }

    void Update()
    {
        if (tiempoPocion > 0f)
        {
            tiempoPocion -= Time.deltaTime;
            if (tiempoPocion <= 0f && vida > 0)
            {
                txtEstado.text = "Efecto de poción terminado";
            }
        }

        if (cooldownAtaque > 0f) cooldownAtaque -= Time.deltaTime;

        if (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.wasPressedThisFrame && marcadorDetectado && vida > 0)
        {
            Vector2 posTouch = Touchscreen.current.primaryTouch.position.ReadValue();
            ProcesarToque(posTouch);
        }

        if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame && marcadorDetectado && vida > 0)
        {
            Vector2 posMouse = Mouse.current.position.ReadValue();
            ProcesarToque(posMouse);
        }

        LeerCodigo();

        if (Keyboard.current != null)
        {
            if (Keyboard.current.pKey.wasPressedThisFrame) ProcesarTextoCodigo("POCION");
            if (Keyboard.current.bKey.wasPressedThisFrame) ProcesarTextoCodigo("BOMBA");
            if (Keyboard.current.rKey.wasPressedThisFrame) Reiniciar();
        }
    }

    private void LeerCodigo()
    {
        if (Time.frameCount % 6 != 0) return;

        BarcodeBehaviour[] lectores = FindObjectsByType<BarcodeBehaviour>(FindObjectsSortMode.None);

        foreach (BarcodeBehaviour lector in lectores)
        {
            if (lector == null || lector.InstanceData == null) continue;

            string texto = lector.InstanceData.Text;
            if (string.IsNullOrEmpty(texto)) continue;

            if (texto == ultimoTextoCodigo && Time.time - ultimaLectura < 3f) continue;

            ultimoTextoCodigo = texto;
            ultimaLectura = Time.time;
            Debug.Log("Código leído: " + texto);
            ProcesarTextoCodigo(texto);
        }
    }

    private void ProcesarToque(Vector3 posicionPantalla)
    {
        if (cooldownAtaque > 0f) return;

        Camera cam = Camera.main;
        if (cam == null) return;

        Ray rayo = cam.ScreenPointToRay(posicionPantalla);
        if (Physics.Raycast(rayo, out RaycastHit impacto))
        {
            if (imageTarget != null && impacto.transform.IsChildOf(imageTarget.transform))
            {
                int danio = danioPorForma[formaSeleccionada];
                if (tiempoPocion > 0f) danio *= 2;

                cooldownAtaque = esperaPorForma[formaSeleccionada];
                AplicarDanio(danio);
            }
        }
    }

    public void ProcesarTextoCodigo(string texto)
    {
        if (string.IsNullOrEmpty(texto) || vida <= 0) return;

        string t = texto.Trim().ToUpper();

        if (t.Contains("POCION") || t.Contains("3CDWIF"))
        {
            DesbloquearPocion();
        }
        else if (t.Contains("BOMBA"))
        {
            DesbloquearBomba();
        }
    }

    private void DesbloquearPocion()
    {
        if (pocionDisponible) return;

        pocionDisponible = true;
        if (btnPocion != null) btnPocion.SetActive(true);
        txtEstado.text = "¡Poción obtenida! Presiona el botón para usarla";
    }

    private void DesbloquearBomba()
    {
        if (bombaDisponible) return;

        bombaDisponible = true;
        if (btnBomba != null) btnBomba.SetActive(true);
        txtEstado.text = "¡Bomba obtenida! Presiona el botón para lanzarla";
    }

    public void UsarPocion()
    {
        if (!pocionDisponible || vida <= 0) return;

        pocionDisponible = false;
        if (btnPocion != null) btnPocion.SetActive(false);
        tiempoPocion = 10f;
        ultimaLectura = Time.time;
        txtEstado.text = "¡Poción activada! Daño x2 durante 10s";
    }

    public void UsarBomba()
    {
        if (!bombaDisponible || vida <= 0) return;

        if (!marcadorDetectado)
        {
            txtEstado.text = "Necesitas al monstruo enfrente para lanzar la bomba";
            return;
        }

        bombaDisponible = false;
        if (btnBomba != null) btnBomba.SetActive(false);
        ultimaLectura = Time.time;

        bool combo = tiempoPocion > 0f;
        int danio = combo ? DANIO_BOMBA * 2 : DANIO_BOMBA;

        AplicarDanio(danio);

        if (vida > 0)
        {
            txtEstado.text = combo
                ? "¡COMBO! Bomba potenciada: -" + danio + " de vida"
                : "¡BOMBAZO! -" + danio + " de vida al monstruo";
        }
    }

    private void AplicarDanio(int cantidad)
    {
        vida = Mathf.Max(0, vida - cantidad);
        puntos += cantidad;

        if (vida == 0)
        {
            txtEstado.text = "¡VICTORIA! Monstruo derrotado";
            ActualizarVisibilidadMonstruo();
            if (btnReiniciar != null) btnReiniciar.SetActive(true);
            if (btnPocion != null) btnPocion.SetActive(false);
            if (btnBomba != null) btnBomba.SetActive(false);
        }

        ActualizarInterfaz();
    }

    public void Reiniciar()
    {
        vida = 100;
        puntos = 0;
        tiempoPocion = 0f;
        cooldownAtaque = 0f;
        pocionDisponible = false;
        bombaDisponible = false;
        ultimoTextoCodigo = "";
        ultimaLectura = -10f;

        if (btnReiniciar != null) btnReiniciar.SetActive(false);
        if (btnPocion != null) btnPocion.SetActive(false);
        if (btnBomba != null) btnBomba.SetActive(false);

        ActualizarInterfaz();
        ActualizarVisibilidadMonstruo();
        txtEstado.text = marcadorDetectado ? "¡Toca al monstruo para atacar!" : "Buscando tarjeta del monstruo...";
    }

    private void ActualizarInterfaz()
    {
        if (txtVida != null) txtVida.text = "Vida: " + vida;
        if (txtPuntos != null) txtPuntos.text = "Puntos: " + puntos;
    }
}