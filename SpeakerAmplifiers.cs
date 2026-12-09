using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;

namespace WindowsToolbox;

internal sealed record SpeakerAmplifier(string Name, string InstanceId);

internal static class SpeakerAmplifiers
{
    private const string MediaClass = "{4d36e96c-e325-11ce-bfc1-08002be10318}";
    private const uint PresentClassDevices = 0x100 | 0x200;
    private const uint BufferSmall = 0x1A;
    private const uint DeviceDescription = 0x01;
    private const uint FriendlyName = 0x0D;

    private static readonly Regex AmplifierName = new(@"\b(?:speaker|audio)[\s-]+amp(?:s|lifier(?:s)?)?\b",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    public static SpeakerAmplifier[] Find()
    {
        for (var attempt = 0; attempt < 3; attempt++)
        {
            CheckResult(CM_Get_Device_ID_List_SizeW(out var length, MediaClass, PresentClassDevices));
            var buffer = new char[length];
            var result = CM_Get_Device_ID_ListW(MediaClass, buffer, length, PresentClassDevices);
            if (result == BufferSmall)
                continue;

            CheckResult(result);
            return new string(buffer).Split('\0', StringSplitOptions.RemoveEmptyEntries)
                .Select(FindAmplifier)
                .OfType<SpeakerAmplifier>()
                .OrderBy(device => device.Name, StringComparer.CurrentCultureIgnoreCase)
                .ThenBy(device => device.InstanceId, StringComparer.OrdinalIgnoreCase)
                .ToArray();
        }

        throw new InvalidOperationException("The device list changed during discovery. Open the menu again to retry.");
    }

    private static SpeakerAmplifier? FindAmplifier(string instanceId)
    {
        if (CM_Locate_DevNodeW(out var device, instanceId, 0) != 0)
            return null;

        var name = ReadName(device, FriendlyName);
        var description = ReadName(device, DeviceDescription);
        if (name is not null && AmplifierName.IsMatch(name))
            return new SpeakerAmplifier(name, instanceId);

        if (description is not null && AmplifierName.IsMatch(description))
            return new SpeakerAmplifier(description, instanceId);

        // This Cirrus family can report a chip name instead of an amplifier label.
        return instanceId.StartsWith(@"ACPI\CSC3551\", StringComparison.OrdinalIgnoreCase)
            ? new SpeakerAmplifier(name ?? description ?? "Cirrus Logic CS35L41 speaker amplifier", instanceId)
            : null;
    }

    private static string? ReadName(uint device, uint property)
    {
        uint size = 0;
        if (CM_Get_DevNode_Registry_PropertyW(device, property, out _, null, ref size, 0) != BufferSmall)
            return null;

        var buffer = new byte[size];
        return CM_Get_DevNode_Registry_PropertyW(device, property, out var type, buffer, ref size, 0) == 0 && type == 1
            ? Encoding.Unicode.GetString(buffer, 0, (int)size).TrimEnd('\0')
            : null;
    }

    private static void CheckResult(uint result)
    {
        if (result != 0)
            throw new InvalidOperationException($"Windows could not enumerate audio devices (Configuration Manager error 0x{result:X}).");
    }

    [DllImport("cfgmgr32.dll", ExactSpelling = true, CharSet = CharSet.Unicode)]
    private static extern uint CM_Get_Device_ID_List_SizeW(out uint length, string filter, uint flags);

    [DllImport("cfgmgr32.dll", ExactSpelling = true, CharSet = CharSet.Unicode)]
    private static extern uint CM_Get_Device_ID_ListW(string filter, [Out] char[] buffer, uint length, uint flags);

    [DllImport("cfgmgr32.dll", ExactSpelling = true, CharSet = CharSet.Unicode)]
    private static extern uint CM_Locate_DevNodeW(out uint device, string instanceId, uint flags);

    [DllImport("cfgmgr32.dll", ExactSpelling = true)]
    private static extern uint CM_Get_DevNode_Registry_PropertyW(uint device, uint property, out uint type,
        [Out] byte[]? buffer, ref uint size, uint flags);
}
