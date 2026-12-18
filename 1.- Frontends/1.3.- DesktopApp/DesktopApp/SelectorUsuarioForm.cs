using DesktopApp.Services;
using DTOs;
using DTOs.Enums;
using DTOs.Usuarios;

namespace DesktopApp;

public partial class SelectorUsuarioForm : Form
{
    private readonly PedidosApiClient _apiClient;
    private readonly ComboBox _cmbUsuarios;
    private readonly Label _lblEstado;
    private readonly Button _btnEntrar;
    private readonly Button _btnReintentar;

    public UsuarioDto? UsuarioSeleccionado { get; private set; }

    //construye la ventana simple para elegir operario o supervisor al abrir
    public SelectorUsuarioForm(PedidosApiClient apiClient)
    {
        InitializeComponent();

        _apiClient = apiClient;

        Text = "Seleccionar usuario - Monitor de pedidos";
        StartPosition = FormStartPosition.CenterScreen;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ClientSize = new Size(380, 185);

        Label lblTitulo = new Label
        {
            Text = "Elige el usuario para trabajar en este puesto:",
            Location = new Point(20, 20),
            Size = new Size(340, 24)
        };

        _cmbUsuarios = new ComboBox
        {
            Location = new Point(20, 50),
            Size = new Size(340, 28),
            DropDownStyle = ComboBoxStyle.DropDownList
        };

        _lblEstado = new Label
        {
            Text = "Cargando usuarios desde la API...",
            Location = new Point(20, 88),
            Size = new Size(340, 34),
            ForeColor = Color.DimGray
        };

        _btnReintentar = new Button
        {
            Text = "Reintentar",
            Location = new Point(150, 134),
            Size = new Size(100, 32)
        };
        _btnReintentar.Click += async (sender, args) => await CargarUsuariosAsync();

        _btnEntrar = new Button
        {
            Text = "Entrar",
            Location = new Point(260, 134),
            Size = new Size(100, 32),
            Enabled = false
        };
        _btnEntrar.Click += BtnEntrar_Click;

        Controls.Add(lblTitulo);
        Controls.Add(_cmbUsuarios);
        Controls.Add(_lblEstado);
        Controls.Add(_btnReintentar);
        Controls.Add(_btnEntrar);

        AcceptButton = _btnEntrar;
        Shown += async (sender, args) => await CargarUsuariosAsync();
    }

    //consulta usuarios en la api o ofrece los usuarios de respaldo si esta desconectada
    private async Task CargarUsuariosAsync()
    {
        _btnEntrar.Enabled = false;
        _btnReintentar.Enabled = false;
        _lblEstado.Text = "Consultando usuarios en la API...";
        _lblEstado.ForeColor = Color.DimGray;

        try
        {
            using CancellationTokenSource cancelacion = new CancellationTokenSource(TimeSpan.FromSeconds(5));
            List<UsuarioDto> usuarios = await _apiClient.ListarUsuariosAsync(cancelacion.Token);

            if (usuarios.Count > 0)
            {
                MostrarUsuarios(usuarios, "Conectado a la API. Selecciona tu usuario.", Color.DarkGreen);
                return;
            }

            MostrarUsuarios(ObtenerUsuariosRespaldo(), "Sin usuarios en API; usando lista local.", Color.DarkOrange);
        }
        catch (Exception)
        {
            MostrarUsuarios(
                ObtenerUsuariosRespaldo(),
                "API sin conexion; puedes entrar con usuario local o reintentar.",
                Color.Firebrick);
        }
        finally
        {
            _btnReintentar.Enabled = true;
        }
    }

    //carga la lista en el combo y habilita el boton de entrada
    private void MostrarUsuarios(List<UsuarioDto> usuarios, string mensaje, Color colorMensaje)
    {
        _cmbUsuarios.DataSource = null;
        _cmbUsuarios.DataSource = usuarios;
        _cmbUsuarios.DisplayMember = nameof(UsuarioDto.Nombre);
        _cmbUsuarios.ValueMember = nameof(UsuarioDto.Id);

        _lblEstado.Text = mensaje;
        _lblEstado.ForeColor = colorMensaje;
        _btnEntrar.Enabled = usuarios.Count > 0;
    }

    //devuelve los tres usuarios base cuando la api aun no esta encendida
    private static List<UsuarioDto> ObtenerUsuariosRespaldo()
    {
        return new List<UsuarioDto>
        {
            new UsuarioDto { Id = 1, Nombre = "Operario 1", Rol = RolUsuario.Operario },
            new UsuarioDto { Id = 2, Nombre = "Operario 2", Rol = RolUsuario.Operario },
            new UsuarioDto { Id = 3, Nombre = "Supervisor 1", Rol = RolUsuario.Supervisor }
        };
    }

    //confirma la seleccion y cierra el dialogo para abrir el monitor
    private void BtnEntrar_Click(object? sender, EventArgs e)
    {
        if (_cmbUsuarios.SelectedItem is not UsuarioDto usuario)
        {
            return;
        }

        UsuarioSeleccionado = usuario;
        DialogResult = DialogResult.OK;
        Close();
    }

    private void SelectorUsuarioForm_Load(object sender, EventArgs e)
    {

    }
}