using DesktopApp.Services;
using DTOs.Enums;
using DTOs.Pedidos;
using DTOs.Usuarios;

namespace DesktopApp;

public partial class MonitorForm : Form
{
    private readonly UsuarioDto _usuarioActual;
    private readonly ConfiguracionDesktop _configuracion;
    private readonly PedidosApiClient _apiClient;
    private readonly CalculadoraUrgencia _calculadoraUrgencia;
    private readonly PoliticaReintento _politicaReintento;
    private readonly CancellationTokenSource _cancelacionMonitor;

    private readonly Label _lblUsuario;
    private readonly Label _lblEstadoConexion;
    private readonly Label _lblResumen;
    private readonly Button _btnTomar;
    private readonly Button _btnActualizar;
    private readonly Button _btnGenerarCarga;
    private readonly GrillaSinParpadeo _grillaPedidos;

    private List<PedidoActivoDto> _pedidosActuales;
    private bool _refrescandoAhora;

    //construye la ventana principal del monitor con grilla virtual y botones de accion
    public MonitorForm(
        UsuarioDto usuarioActual,
        ConfiguracionDesktop configuracion,
        PedidosApiClient apiClient,
        CalculadoraUrgencia calculadoraUrgencia,
        PoliticaReintento politicaReintento)
    {
        InitializeComponent();

        _usuarioActual = usuarioActual;
        _configuracion = configuracion;
        _apiClient = apiClient;
        _calculadoraUrgencia = calculadoraUrgencia;
        _politicaReintento = politicaReintento;
        _cancelacionMonitor = new CancellationTokenSource();
        _pedidosActuales = new List<PedidoActivoDto>();

        Text = "Monitor de alistamiento de pedidos";
        StartPosition = FormStartPosition.CenterScreen;
        Size = new Size(980, 620);
        MinimumSize = new Size(760, 480);

        Panel panelSuperior = new Panel
        {
            Dock = DockStyle.Top,
            Height = 86,
            Padding = new Padding(12, 10, 12, 8),
            BackColor = Color.WhiteSmoke
        };

        _lblUsuario = new Label
        {
            Text = $"Usuario: {_usuarioActual.Nombre} ({_usuarioActual.Rol})",
            Location = new Point(12, 12),
            AutoSize = true,
            Font = new Font(Font, FontStyle.Bold)
        };

        _lblEstadoConexion = new Label
        {
            Text = "Cargando pedidos...",
            Location = new Point(12, 38),
            Size = new Size(420, 22),
            ForeColor = Color.DimGray
        };

        _lblResumen = new Label
        {
            Text = "Activos: 0",
            Location = new Point(12, 60),
            AutoSize = true,
            ForeColor = Color.DimGray
        };

        _btnTomar = new Button
        {
            Text = "Tomar pedido",
            Size = new Size(130, 36),
            Margin = new Padding(6, 0, 0, 0)
        };
        _btnTomar.Click += BtnTomar_Click;

        _btnActualizar = new Button
        {
            Text = "Actualizar",
            Size = new Size(105, 36),
            Margin = new Padding(6, 0, 0, 0)
        };
        _btnActualizar.Click += BtnActualizar_Click;

        _btnGenerarCarga = new Button
        {
            Text = "Generar 2000",
            Size = new Size(125, 36),
            Margin = new Padding(6, 0, 0, 0)
        };
        _btnGenerarCarga.Click += BtnGenerarCarga_Click;

        FlowLayoutPanel panelBotones = new FlowLayoutPanel
        {
            Dock = DockStyle.Right,
            AutoSize = true,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false,
            Padding = new Padding(0, 14, 4, 0)
        };
        panelBotones.Controls.Add(_btnTomar);
        panelBotones.Controls.Add(_btnActualizar);
        panelBotones.Controls.Add(_btnGenerarCarga);

        panelSuperior.Controls.Add(_lblUsuario);
        panelSuperior.Controls.Add(_lblEstadoConexion);
        panelSuperior.Controls.Add(_lblResumen);
        panelSuperior.Controls.Add(panelBotones);

        _grillaPedidos = CrearGrillaVirtual();

        Controls.Add(_grillaPedidos);
        Controls.Add(panelSuperior);

        Shown += MonitorForm_Shown;
        FormClosing += MonitorForm_FormClosing;
    }

    //configura el DataGridView en modo virtual para soportar miles de filas sin lentitud
    private GrillaSinParpadeo CrearGrillaVirtual()
    {
        GrillaSinParpadeo grilla = new GrillaSinParpadeo
        {
            Dock = DockStyle.Fill,
            VirtualMode = true,
            ReadOnly = true,
            AllowUserToAddRows = false,
            AllowUserToDeleteRows = false,
            AllowUserToResizeRows = false,
            MultiSelect = false,
            RowHeadersVisible = false,
            SelectionMode = DataGridViewSelectionMode.FullRowSelect,
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.None,
            BackgroundColor = Color.White
        };

        grilla.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Pedido", Width = 115 });
        grilla.Columns.Add(new DataGridViewTextBoxColumn
        {
            HeaderText = "Cliente",
            AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill
        });
        grilla.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Entrega", Width = 90 });
        grilla.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Faltante", Width = 135 });
        grilla.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Estado", Width = 135 });
        grilla.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Tomado por", Width = 150 });

        grilla.CellValueNeeded += GrillaPedidos_CellValueNeeded;
        grilla.CellFormatting += GrillaPedidos_CellFormatting;

        return grilla;
    }

    //arranca los ciclos asincronos de refresco de datos y repintado de colores
    private void MonitorForm_Shown(object? sender, EventArgs e)
    {
        _ = IniciarCicloRefrescoAsync();
        _ = IniciarCicloRepintadoAsync();
    }

    //cancela los ciclos en curso al cerrar la ventana
    private void MonitorForm_FormClosing(object? sender, FormClosingEventArgs e)
    {
        _cancelacionMonitor.Cancel();
        _cancelacionMonitor.Dispose();
    }

    //consulta la api periodicamente sin solapar peticiones y aplica backoff si hay caida
    private async Task IniciarCicloRefrescoAsync()
    {
        int intervaloNormal = _configuracion.Monitor.IntervaloRefrescoSegundos;
        if (intervaloNormal <= 0)
        {
            intervaloNormal = 5;
        }

        using PeriodicTimer temporizadorNormal = new PeriodicTimer(TimeSpan.FromSeconds(intervaloNormal));

        try
        {
            while (!_cancelacionMonitor.IsCancellationRequested)
            {
                TimeSpan? esperaReintento = await RefrescarPedidosUnaVezAsync(_cancelacionMonitor.Token);

                if (esperaReintento == null)
                {
                    bool continuar = await temporizadorNormal.WaitForNextTickAsync(_cancelacionMonitor.Token);
                    if (!continuar)
                    {
                        break;
                    }
                }
                else
                {
                    using PeriodicTimer temporizadorReintento = new PeriodicTimer(esperaReintento.Value);
                    bool continuarReintento = await temporizadorReintento.WaitForNextTickAsync(_cancelacionMonitor.Token);
                    if (!continuarReintento)
                    {
                        break;
                    }
                }
            }
        }
        catch (OperationCanceledException)
        {
            //detencion esperada al cerrar el formulario
        }
        catch (ObjectDisposedException)
        {
            //detencion esperada si el token se libero al cerrar
        }
    }

    //repinta solo las filas visibles periodicamente para actualizar colores sin datos nuevos
    private async Task IniciarCicloRepintadoAsync()
    {
        int intervaloRepintado = _configuracion.Monitor.IntervaloRepintadoSegundos;
        if (intervaloRepintado <= 0)
        {
            intervaloRepintado = 2;
        }

        using PeriodicTimer temporizadorRepintado = new PeriodicTimer(TimeSpan.FromSeconds(intervaloRepintado));

        try
        {
            while (await temporizadorRepintado.WaitForNextTickAsync(_cancelacionMonitor.Token))
            {
                if (_pedidosActuales.Count > 0 && !IsDisposed)
                {
                    _grillaPedidos.Invalidate();
                }
            }
        }
        catch (OperationCanceledException)
        {
            //detencion esperada al cerrar el formulario
        }
        catch (ObjectDisposedException)
        {
            //detencion esperada si el token se libero al cerrar
        }
    }

    //ejecuta una consulta a la api y devuelve el tiempo de espera solo si fallo la conexion
    private async Task<TimeSpan?> RefrescarPedidosUnaVezAsync(CancellationToken cancellationToken)
    {
        if (_refrescandoAhora)
        {
            return null;
        }

        _refrescandoAhora = true;

        try
        {
            ListaPedidosActivosDto respuesta = await _apiClient.ListarPedidosActivosAsync(cancellationToken);
            _politicaReintento.RegistrarExito();

            ActualizarListaManteniendoVista(respuesta.Pedidos);

            DateTime horaServidorLocal = respuesta.HoraServidorUtc.ToLocalTime();
            _lblEstadoConexion.Text = $"En linea (ultima actualizacion {horaServidorLocal:HH:mm:ss})";
            _lblEstadoConexion.ForeColor = Color.DarkGreen;
            _lblResumen.Text = $"Activos: {_pedidosActuales.Count}";

            return null;
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception)
        {
            //si es timeout de httpclient u otro fallo de red conserva la ultima lista y aplica r4
            TimeSpan espera = _politicaReintento.RegistrarFallo();
            string aviso = _politicaReintento.ObtenerMensajeSinConexion();
            _lblEstadoConexion.Text = $"{aviso} (reintento en {(int)espera.TotalSeconds} s)";
            _lblEstadoConexion.ForeColor = Color.Firebrick;

            return espera;
        }
        finally
        {
            _refrescandoAhora = false;
        }
    }

    //reemplaza los datos en memoria conservando la fila seleccionada y el scroll
    private void ActualizarListaManteniendoVista(List<PedidoActivoDto> pedidosNuevos)
    {
        int? idSeleccionado = ObtenerPedidoSeleccionadoId();
        int primerIndiceVisible = -1;
        if (_grillaPedidos.RowCount > 0)
        {
            primerIndiceVisible = _grillaPedidos.FirstDisplayedScrollingRowIndex;
        }

        _pedidosActuales = pedidosNuevos;
        _grillaPedidos.RowCount = _pedidosActuales.Count;

        if (_pedidosActuales.Count == 0)
        {
            _grillaPedidos.Invalidate();
            return;
        }

        if (idSeleccionado != null)
        {
            int indiceEncontrado = _pedidosActuales.FindIndex(pedido => pedido.Id == idSeleccionado.Value);
            if (indiceEncontrado >= 0)
            {
                _grillaPedidos.ClearSelection();
                _grillaPedidos.Rows[indiceEncontrado].Selected = true;

                if (_grillaPedidos.Columns.Count > 0)
                {
                    _grillaPedidos.CurrentCell = _grillaPedidos.Rows[indiceEncontrado].Cells[0];
                }
            }
        }

        if (primerIndiceVisible >= 0 && primerIndiceVisible < _pedidosActuales.Count)
        {
            _grillaPedidos.FirstDisplayedScrollingRowIndex = primerIndiceVisible;
        }

        _grillaPedidos.Invalidate();
    }

    //obtiene el id del pedido actualmente seleccionado en la grilla
    private int? ObtenerPedidoSeleccionadoId()
    {
        if (_grillaPedidos.CurrentRow == null)
        {
            return null;
        }

        int indice = _grillaPedidos.CurrentRow.Index;
        if (indice < 0 || indice >= _pedidosActuales.Count)
        {
            return null;
        }

        return _pedidosActuales[indice].Id;
    }

    //entrega a la grilla virtual solo el texto de la celda visible solicitada
    private void GrillaPedidos_CellValueNeeded(object? sender, DataGridViewCellValueEventArgs e)
    {
        if (e.RowIndex < 0 || e.RowIndex >= _pedidosActuales.Count)
        {
            return;
        }

        PedidoActivoDto pedido = _pedidosActuales[e.RowIndex];

        switch (e.ColumnIndex)
        {
            case 0:
                e.Value = pedido.Numero;
                break;
            case 1:
                e.Value = pedido.Cliente;
                break;
            case 2:
                DateTime entregaLocal = DateTime.SpecifyKind(pedido.EntregaPrometidaUtc, DateTimeKind.Utc).ToLocalTime();
                e.Value = entregaLocal.ToString("HH:mm");
                break;
            case 3:
                int minutos = _calculadoraUrgencia.CalcularMinutosRestantes(pedido.EntregaPrometidaUtc);
                if (minutos < 0)
                {
                    e.Value = $"Vencido ({Math.Abs(minutos)} min)";
                }
                else
                {
                    e.Value = $"{minutos} min";
                }
                break;
            case 4:
                if (pedido.Estado == EstadoPedido.EnAlistamiento)
                {
                    e.Value = "En alistamiento";
                }
                else
                {
                    e.Value = "Pendiente";
                }
                break;
            case 5:
                if (string.IsNullOrWhiteSpace(pedido.TomadoPorNombre))
                {
                    e.Value = "-";
                }
                else
                {
                    e.Value = pedido.TomadoPorNombre;
                }
                break;
        }
    }

    //pinta cada celda visible segun el nivel de urgencia calculado con el reloj del servidor
    private void GrillaPedidos_CellFormatting(object? sender, DataGridViewCellFormattingEventArgs e)
    {
        if (e.RowIndex < 0 || e.RowIndex >= _pedidosActuales.Count || e.CellStyle == null)
        {
            return;
        }

        PedidoActivoDto pedido = _pedidosActuales[e.RowIndex];
        NivelUrgencia urgencia = _calculadoraUrgencia.CalcularUrgencia(pedido.EntregaPrometidaUtc);

        if (urgencia == NivelUrgencia.Rojo)
        {
            e.CellStyle.BackColor = Color.FromArgb(255, 205, 210);
            e.CellStyle.ForeColor = Color.FromArgb(140, 20, 20);
            return;
        }

        if (urgencia == NivelUrgencia.Amarillo)
        {
            e.CellStyle.BackColor = Color.FromArgb(255, 243, 190);
            e.CellStyle.ForeColor = Color.FromArgb(120, 85, 0);
            return;
        }

        e.CellStyle.BackColor = Color.FromArgb(212, 237, 218);
        e.CellStyle.ForeColor = Color.FromArgb(20, 90, 40);
    }

    //envia la solicitud de toma del pedido seleccionado y muestra conflicto si otro gano
    private async void BtnTomar_Click(object? sender, EventArgs e)
    {
        int? pedidoId = ObtenerPedidoSeleccionadoId();
        if (pedidoId == null)
        {
            MessageBox.Show(this, "Selecciona primero un pedido de la lista.", "Atencion", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        _btnTomar.Enabled = false;

        try
        {
            ResultadoAccionCliente resultado = await _apiClient.TomarPedidoAsync(pedidoId.Value, _cancelacionMonitor.Token);
            if (resultado.FueExitosa)
            {
                _lblEstadoConexion.Text = resultado.Mensaje;
                _lblEstadoConexion.ForeColor = Color.DarkGreen;
            }
            else
            {
                MessageBox.Show(this, resultado.Mensaje, "No se pudo tomar el pedido", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }

            await RefrescarPedidosUnaVezAsync(_cancelacionMonitor.Token);
        }
        catch (OperationCanceledException)
        {
            //cancelacion esperada al cerrar la ventana
        }
        catch (Exception)
        {
            MessageBox.Show(
                this,
                "No hay conexion con la API para tomar el pedido en este momento.",
                "Sin conexion",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        }
        finally
        {
            if (!IsDisposed)
            {
                _btnTomar.Enabled = true;
            }
        }
    }

    //fuerza una consulta inmediata de los pedidos activos
    private async void BtnActualizar_Click(object? sender, EventArgs e)
    {
        _btnActualizar.Enabled = false;

        try
        {
            await RefrescarPedidosUnaVezAsync(_cancelacionMonitor.Token);
        }
        catch (OperationCanceledException)
        {
            //cancelacion esperada al cerrar la ventana
        }
        finally
        {
            if (!IsDisposed)
            {
                _btnActualizar.Enabled = true;
            }
        }
    }

    //genera un lote de 2000 pedidos en la api para probar rendimiento r6
    private async void BtnGenerarCarga_Click(object? sender, EventArgs e)
    {
        _btnGenerarCarga.Enabled = false;

        try
        {
            int creados = await _apiClient.GenerarLoteCargaAsync(_cancelacionMonitor.Token);
            _lblEstadoConexion.Text = $"Se generaron {creados} pedidos de prueba.";
            _lblEstadoConexion.ForeColor = Color.DarkGreen;
            await RefrescarPedidosUnaVezAsync(_cancelacionMonitor.Token);
        }
        catch (OperationCanceledException)
        {
            //cancelacion esperada al cerrar la ventana
        }
        catch (Exception)
        {
            MessageBox.Show(
                this,
                "No se pudo generar el lote de pedidos. Verifica que la API este encendida.",
                "Error",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        }
        finally
        {
            if (!IsDisposed)
            {
                _btnGenerarCarga.Enabled = true;
            }
        }
    }

    private class GrillaSinParpadeo : DataGridView
    {
        //activa doble bufer para evitar parpadeo en la grilla virtual al refrescar
        public GrillaSinParpadeo()
        {
            DoubleBuffered = true;
        }
    }

    private void MonitorForm_Load(object sender, EventArgs e)
    {

    }
}