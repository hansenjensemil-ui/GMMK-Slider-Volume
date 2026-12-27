using System;
using System.Drawing;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;
using HidLibrary;

class Program
{
    const int VendorId = 0x320F;
    const int ProductId = 0x5088;
    const int SliderMax = 3700;

    static int lastVolume = -1;
    static volatile bool running = true;
    static HidDevice? slider;
    static IAudioEndpointVolume? volumeControl;
    static NotifyIcon? trayIcon;

    [STAThread]
    static void Main()
    {
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);

        volumeControl = GetVolumeControl();
        if (volumeControl == null)
        {
            MessageBox.Show("Kunne ikke faa volume control.", "GMMK Slider", MessageBoxButtons.OK, MessageBoxIcon.Error);
            return;
        }

        var devices = HidDevices.Enumerate(VendorId, ProductId).ToList();
        if (devices.Count < 5)
        {
            MessageBox.Show("GMMK Numpad ikke fundet.", "GMMK Slider", MessageBoxButtons.OK, MessageBoxIcon.Error);
            return;
        }

        slider = devices[4];
        try
        {
            slider.OpenDevice();
        }
        catch
        {
            MessageBox.Show("Kunne ikke abne enheden. Kor som administrator.", "GMMK Slider", MessageBoxButtons.OK, MessageBoxIcon.Error);
            return;
        }

        trayIcon = new NotifyIcon
        {
            Icon = SystemIcons.Application,
            Text = "GMMK Slider Volume",
            Visible = true
        };

        var menu = new ContextMenuStrip();
        menu.Items.Add("Afslut", null, (s, e) => Exit());
        trayIcon.ContextMenuStrip = menu;
        trayIcon.DoubleClick += (s, e) => Exit();

        var thread = new Thread(ReadLoop) { IsBackground = true };
        thread.Start();

        Application.Run();
    }

    static void Exit()
    {
        running = false;
        slider?.CloseDevice();
        if (trayIcon != null)
        {
            trayIcon.Visible = false;
            trayIcon.Dispose();
        }
        Application.Exit();
    }

    static void ReadLoop()
    {
        while (running)
        {
            try
            {
                var report = slider?.ReadReport(100);
                if (report?.Data == null || report.Data.Length < 5)
                    continue;

                int sliderValue = report.Data[3] | (report.Data[4] << 8);
                int targetVolume = Math.Clamp(sliderValue * 100 / SliderMax, 0, 100);

                if (targetVolume != lastVolume && volumeControl != null)
                {
                    volumeControl.SetMasterVolumeLevelScalar(targetVolume / 100f, Guid.Empty);
                    lastVolume = targetVolume;

                    if (trayIcon != null)
                        trayIcon.Text = $"GMMK Slider: {targetVolume}%";
                }
            }
            catch
            {
                Thread.Sleep(100);
            }
        }
    }

    static IAudioEndpointVolume? GetVolumeControl()
    {
        try
        {
            var enumerator = (IMMDeviceEnumerator)new MMDeviceEnumerator();
            enumerator.GetDefaultAudioEndpoint(0, 1, out var device);
            device.Activate(typeof(IAudioEndpointVolume).GUID, 0, IntPtr.Zero, out var obj);
            return (IAudioEndpointVolume)obj;
        }
        catch
        {
            return null;
        }
    }
}

[ComImport, Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")]
class MMDeviceEnumerator { }

[Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IMMDeviceEnumerator
{
    int EnumAudioEndpoints(int dataFlow, int stateMask, out IntPtr devices);
    int GetDefaultAudioEndpoint(int dataFlow, int role, out IMMDevice device);
}

[Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IMMDevice
{
    int Activate([MarshalAs(UnmanagedType.LPStruct)] Guid iid, int clsCtx, IntPtr activationParams, [MarshalAs(UnmanagedType.IUnknown)] out object iface);
}

[Guid("5CDF2C82-841E-4546-9722-0CF74078229A"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IAudioEndpointVolume
{
    int RegisterControlChangeNotify(IntPtr client);
    int UnregisterControlChangeNotify(IntPtr client);
    int GetChannelCount(out int count);
    int SetMasterVolumeLevel(float level, Guid eventContext);
    int SetMasterVolumeLevelScalar(float level, Guid eventContext);
    int GetMasterVolumeLevel(out float level);
    int GetMasterVolumeLevelScalar(out float level);
}
