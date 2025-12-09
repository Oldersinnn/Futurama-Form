using Futurama_Form.Models;
using ImageMagick;
using System;
using System.Collections.Generic;
using System.IO;
using System.Net.Http;
using System.Net.Http.Json; // Necesario para PostAsJsonAsync
using System.Text.Json;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Drawing;

namespace Futurama_Form
{
    public partial class Form1 : Form
    {
        // 1. VARIABLE ESTATICA PARA ALMACENAR EL TOKEN
        private static string _jwtToken = null;

        private static readonly HttpClient _httpClient = new HttpClient();

        // URLs Base de TU PROPIA API de .NET 8
        private const string ApiBaseUrl = "https://localhost:7165/"; // La URL base
        private const string CharacterUrl = ApiBaseUrl + "api/Futurama/character/";
        private const string AllCharactersUrl = ApiBaseUrl + "api/Futurama/all";
        private const string LoginUrl = ApiBaseUrl + "api/Auth/login"; // Endpoint de Login

        public Form1()
        {
            InitializeComponent();
            _httpClient.BaseAddress = new Uri(ApiBaseUrl); // Configurar la URL Base

            // Inicialización de controles (solo para mantener tu código original)
            txtNombre.Enabled = false;
            txtGenero.Enabled = false;
            txtEspecie.Enabled = false;
            txtCreado.Enabled = false;
            lblStatus.Text = "Token: Desconectado.";
        }

        // 2. METODO PARA INICIAR SESIÓN Y OBTENER EL TOKEN

        // El resto de los métodos ahora usarán automáticamente el token
        // porque se configuró en _httpClient.DefaultRequestHeaders.Authorization

        // Método auxiliar para cargar la imagen en el PictureBox (Sin cambios)
        private async Task LoadImageFromUrl(string imageUrl)
        {
            picImage.Image = null;

            try
            {
                // 1. Obtener los bytes de la imagen WebP
                byte[] imageBytes = await _httpClient.GetByteArrayAsync(imageUrl);
                // ... (tu lógica Magick.NET) ...
                if (imageBytes == null || imageBytes.Length == 0)
                {
                    MessageBox.Show("Error: La descarga de la imagen devolvió datos vacíos.");
                    return;
                }

                // 2. Usar Magick.NET para cargar los bytes WebP
                using (var image = new MagickImage(imageBytes))
                {
                    // 3. Convertir la imagen Magick a PNG en memoria (formato que WinForms entiende)
                    using (var memoryStream = new MemoryStream())
                    {
                        image.Write(memoryStream, MagickFormat.Png); // Convertir y escribir en el stream
                        memoryStream.Seek(0, SeekOrigin.Begin); // Volver al inicio del stream

                        // 4. Cargar el PNG convertido en el PictureBox
                        picImage.Image = Image.FromStream(memoryStream);
                        picImage.SizeMode = PictureBoxSizeMode.Zoom;
                    }
                }
            }
            catch (HttpRequestException)
            {
                MessageBox.Show("Error de red: No se pudo acceder a la URL de la imagen.");
            }
            catch (MagickException magEx)
            {
                // Captura errores específicos de Magick.NET (ej. archivo WebP corrupto)
                MessageBox.Show($"Error de Magick.NET: No se pudo procesar la imagen WebP. {magEx.Message}");
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ocurrió un error inesperado al cargar la imagen: {ex.Message}");
            }
        }

        private async void btnMostrar_Click_1(object sender, EventArgs e)
        {
            if (string.IsNullOrEmpty(_jwtToken))
            {
                lblStatus.Text = "Token: Se requiere iniciar sesión antes de consultar la API.";
                return;
            }

            if (!int.TryParse(txtIdBusqueda.Text, out int characterId))
            {
                MessageBox.Show("Por favor, introduce un ID de personaje válido (un número entero).");
                return;
            }

            try
            {
                // 2. Construir la URL completa
                string requestUrl = $"{CharacterUrl}{characterId}";

                // 3. Realizar la petición HTTP GET
                // El token ya está adjunto en el header de _httpClient
                HttpResponseMessage response = await _httpClient.GetAsync(requestUrl);

                // 4. Verificar si la respuesta fue exitosa (código 200 OK)
                if (response.IsSuccessStatusCode)
                {
                    // Leer el contenido JSON
                    string jsonContent = await response.Content.ReadAsStringAsync();

                    // Deserializar el JSON al modelo C#
                    var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
                    FuturamaCharacter character = JsonSerializer.Deserialize<FuturamaCharacter>(jsonContent, options);

                    if (character != null)
                    {
                        // 5. Mostrar los datos en los controles de WinForms
                        txtNombre.Text = character.Name;
                        txtGenero.Text = character.Gender;
                        txtEspecie.Text = character.Species;
                        // Formato de fecha
                        txtCreado.Text = character.CreatedAt.ToLocalTime().ToString("dd/MM/yyyy HH:mm:ss");

                        // 6. Cargar la imagen usando la URL
                        await LoadImageFromUrl(character.Image);
                    }
                    else
                    {
                        MessageBox.Show("Error al deserializar los datos del personaje.");
                    }
                }
                else if (response.StatusCode == System.Net.HttpStatusCode.Unauthorized)
                {
                    lblStatus.Text = "Token: Acceso denegado (401). El token expiró o es inválido.";
                    MessageBox.Show("Tu sesión ha expirado. Por favor, vuelve a iniciar sesión.", "Sesión Expirada");
                    // Opcional: Revertir el estado
                    btnLogin.Enabled = true;
                    txtUsuario.Enabled = true;
                    txtPassword.Enabled = true;
                }
                else
                {
                    // Mostrar el código de error (ej. 404 Not Found)
                    MessageBox.Show($"Error al consultar la API. Código: {response.StatusCode}.", "Error de API");
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ocurrió un error inesperado: {ex.Message}");
            }
        }

        private async void btnCargarTodos_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrEmpty(_jwtToken))
            {
                lblStatus.Text = "Token: Se requiere iniciar sesión antes de consultar la API.";
                return;
            }

            dgvPersonajes.DataSource = null;

            try
            {
                // 1. Realizar la petición HTTP GET a la lista
                // El token ya está adjunto en el header de _httpClient
                HttpResponseMessage response = await _httpClient.GetAsync(AllCharactersUrl);

                if (response.IsSuccessStatusCode)
                {
                    string jsonContent = await response.Content.ReadAsStringAsync();

                    // 2. Deserializar el JSON a una LISTA de personajes
                    var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
                    List<FuturamaCharacter> characters = JsonSerializer.Deserialize<List<FuturamaCharacter>>(jsonContent, options);

                    if (characters != null && characters.Count > 0)
                    {
                        // 3. Asignar la lista como fuente de datos del DataGridView
                        dgvPersonajes.DataSource = characters;

                        // Opcional: Ocultar la columna de imagen (la URL es muy larga)
                        if (dgvPersonajes.Columns.Contains("Image"))
                        {
                            dgvPersonajes.Columns["Image"].Visible = false;
                        }
                    }
                    else
                    {
                        MessageBox.Show("La API devolvió una lista vacía.", "Advertencia");
                    }
                }
                else if (response.StatusCode == System.Net.HttpStatusCode.Unauthorized)
                {
                    lblStatus.Text = "Token: Acceso denegado (401). El token expiró o es inválido.";
                    MessageBox.Show("Tu sesión ha expirado. Por favor, vuelve a iniciar sesión.", "Sesión Expirada");
                    // Opcional: Revertir el estado
                    btnLogin.Enabled = true;
                    txtUsuario.Enabled = true;
                    txtPassword.Enabled = true;
                }
                else
                {
                    MessageBox.Show($"Error al consultar la API. Código: {response.StatusCode}.", "Error de API");
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ocurrió un error: {ex.Message}", "Error Inesperado");
            }
        }

        private async Task btnLogin_ClickAsync(object sender, EventArgs e)
        {
            lblStatus.Text = "Token: Conectando...";

            var loginRequest = new
            {
                Username = txtUsuario.Text,
                Password = txtPassword.Text
            };

            try
            {
                // El método PostAsJsonAsync requiere System.Net.Http.Json
                HttpResponseMessage response = await _httpClient.PostAsJsonAsync(LoginUrl, loginRequest);

                if (response.IsSuccessStatusCode)
                {
                    string jsonResponse = await response.Content.ReadAsStringAsync();

                    var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
                    var loginData = JsonSerializer.Deserialize<LoginResponse>(jsonResponse, options);

                    _jwtToken = loginData?.Token;

                    if (!string.IsNullOrEmpty(_jwtToken))
                    {
                        lblStatus.Text = "Token: CONECTADO. Listo para usar API.";
                        // 💡 Almacenar el token en el HttpClient para que lo use automáticamente
                        // en TODAS las peticiones futuras (GET, POST, etc.)
                        _httpClient.DefaultRequestHeaders.Authorization =
                            new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", _jwtToken);

                        btnLogin.Enabled = false;
                        txtUsuario.Enabled = false;
                        txtPassword.Enabled = false;
                    }
                    else
                    {
                        lblStatus.Text = "Token: Error. Token recibido vacío.";
                    }
                }
                else
                {
                    string error = await response.Content.ReadAsStringAsync();
                    lblStatus.Text = $"Token: Falló Login ({response.StatusCode}). Credenciales inválidas.";
                    _jwtToken = null;
                }
            }
            catch (HttpRequestException ex)
            {
                lblStatus.Text = $"Token: Error de Conexión. API no accesible. {ex.Message}";
                _jwtToken = null;
            }
        }
    }

    // 3. MODELO DE RESPUESTA DE LOGIN
    // Debe estar definida en tu proyecto (puede ser en Form1.cs o en Futurama_Form.Models)
    public class LoginResponse
    {
        public string Token { get; set; }
    }
}
