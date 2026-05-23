Imports System.IO.Ports
Imports System.Net.Sockets
Imports System.Text
Imports System.Threading

Public Class Form1

    ' El puerto serie moderno creado directo por código
    Private WithEvents PuertoSerie As New SerialPort()

    ' Variables para control de red IP
    Private clienteIP As TcpClient
    Private flujoRed As NetworkStream
    Private hiloEscuchaIP As Thread
    Private conectadoPorIP As Boolean = False

    ' 1. AL CARGAR EL SOFTWARE
    Private Sub Form1_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        TextBox1.Text = "Terminal Híbrida VS 2022 lista. Presiona Conectar..." & Environment.NewLine
        TextBox2.Text = "COM4"
    End Sub

    ' 2. BOTÓN CONECTAR / DESCONECTAR (Button1)
    Private Sub Button1_Click(sender As Object, e As EventArgs) Handles Button1.Click
        Try
            ' Si la casilla CheckBox1 está marcada, conectamos por IP
            If CheckBox1.Checked Then
                If Not conectadoPorIP Then
                    Dim direccionIP As String = TextBox2.Text.Trim()

                    clienteIP = New TcpClient()
                    clienteIP.Connect(direccionIP, 23) ' Puerto 23 Telnet
                    flujoRed = clienteIP.GetStream()

                    conectadoPorIP = True
                    Button1.Text = "Desconectar"
                    TextBox1.AppendText("--- Conectado por IP a: " & direccionIP & " (Puerto 23) ---" & Environment.NewLine)

                    hiloEscuchaIP = New Thread(AddressOf EscucharRedIP)
                    hiloEscuchaIP.IsBackground = True
                    hiloEscuchaIP.Start()
                Else
                    CerrarConexionIP()
                End If
            Else
                ' Si no está marcada, abrimos cable físico
                If Not PuertoSerie.IsOpen Then
                    PuertoSerie.PortName = TextBox2.Text.Trim().ToUpper()
                    PuertoSerie.BaudRate = 9600
                    PuertoSerie.Parity = Parity.None
                    PuertoSerie.DataBits = 8
                    PuertoSerie.StopBits = StopBits.One

                    PuertoSerie.Open()

                    Button1.Text = "Desconectar"
                    TextBox1.AppendText("--- Puerto " & PuertoSerie.PortName & " Abierto ---" & Environment.NewLine)
                Else
                    PuertoSerie.Close()
                    Button1.Text = "Conectar"
                    TextBox1.AppendText("--- Puerto Cerrado ---" & Environment.NewLine)
                End If
            End If

        Catch ex As Exception
            MessageBox.Show("Error al conectar: " & ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error)
            conectadoPorIP = False
            Button1.Text = "Conectar"
        End Try
    End Sub

    ' 3. RECEPCIÓN SERIAL AUTOMÁTICA
    Private Sub PuertoSerie_DataReceived(sender As Object, e As SerialDataReceivedEventArgs) Handles PuertoSerie.DataReceived
        Try
            Dim incoming As String = PuertoSerie.ReadExisting()
            Me.Invoke(Sub()
                          TextBox1.AppendText(incoming)
                      End Sub)
        Catch ex As Exception
        End Try
    End Sub

    ' 4. RECEPCIÓN RED IP
    Private Sub EscucharRedIP()
        Dim buffer(1024) As Byte
        Dim bytesLeidos As Integer

        While conectadoPorIP
            Try
                If flujoRed IsNot Nothing AndAlso flujoRed.DataAvailable Then
                    bytesLeidos = flujoRed.Read(buffer, 0, buffer.Length)
                    If bytesLeidos > 0 Then
                        Dim incoming As String = Encoding.ASCII.GetString(buffer, 0, bytesLeidos)
                        Me.Invoke(Sub()
                                      TextBox1.AppendText(incoming)
                                  End Sub)
                    End If
                End If
                Thread.Sleep(30)
            Catch ex As Exception
                Exit While
            End Try
        End While
    End Sub

    Private Sub CerrarConexionIP()
        conectadoPorIP = False
        If flujoRed IsNot Nothing Then flujoRed.Close()
        If clienteIP IsNot Nothing Then clienteIP.Close()
        Button1.Text = "Conectar"
        TextBox1.AppendText("--- Conexión IP Finalizada ---" & Environment.NewLine)
    End Sub

    ' 5. ACERCA DE (Button2)
    Private Sub Button2_Click(sender As Object, e As EventArgs) Handles Button2.Click
        Dim mensaje As String = "Cisco Terminal Emulator v4.0" & vbCrLf &
                                "Desarrollador: Victor" & vbCrLf &
                                "Entorno Híbrido VS 2022."
        MessageBox.Show(mensaje, "Acerca de", MessageBoxButtons.OK, MessageBoxIcon.Information)
    End Sub

    ' 6. CIERRE SEGURO
    Private Sub Form1_FormClosing(sender As Object, e As FormClosingEventArgs) Handles Me.FormClosing
        If PuertoSerie.IsOpen Then PuertoSerie.Close()
        CerrarConexionIP()
    End Sub
End Class
