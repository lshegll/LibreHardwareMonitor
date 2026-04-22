// This Source Code Form is subject to the terms of the Mozilla Public License, v. 2.0.
// If a copy of the MPL was not distributed with this file, You can obtain one at http://mozilla.org/MPL/2.0/.
// Copyright (C) LibreHardwareMonitor and Contributors.
// All Rights Reserved.

using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

namespace LibreHardwareMonitor.Hardware.Motherboard.Lpc.EC;

/// <summary>
/// ASUS laptop EC access via the ATKACPI (ATK0100) ACPI device driver.
/// Used by ASUS ROG/TUF/Zephyrus laptops where direct EC port access is not available.
/// Fan speeds are read via DSTS ACPI method calls through DeviceIoControl.
/// </summary>
public class AtkacpiEmbeddedControllerIO : IEmbeddedControllerIO
{
    private const string DeviceName = @"\\.\ATKACPI";
    private const uint ControlCode = 0x0022240C;
    private const uint DstsMethodId = 0x53545344; // "DSTS" in little-endian ASCII
    private const uint AtkacpiDeviceIdBase = 0x00110000;

    private const uint GenericRead = 0x80000000;
    private const uint GenericWrite = 0x40000000;
    private const uint FileShareRead = 0x00000001;
    private const uint FileShareWrite = 0x00000002;
    private const uint OpenExisting = 3;
    private const uint FileAttributeNormal = 0x00000080;

    private SafeFileHandle _handle;
    private bool _disposed;

    public AtkacpiEmbeddedControllerIO()
    {
        _handle = CreateFile(
            DeviceName,
            GenericRead | GenericWrite,
            FileShareRead | FileShareWrite,
            IntPtr.Zero,
            OpenExisting,
            FileAttributeNormal,
            IntPtr.Zero);

        if (_handle.IsInvalid)
        {
            throw new EmbeddedController.IOException(
                $"Failed to open ATKACPI device. Error: {Marshal.GetLastWin32Error()}. " +
                "Ensure ASUS ATK driver is installed (typically via G-Helper or Armoury Crate).");
        }
    }

    /// <summary>
    /// Reads fan values from ASUS ATKACPI driver.
    /// Register addresses are mapped to ATKACPI device IDs:
    ///   0x0013 -> CPU Fan (ATKACPI 0x00110013)
    ///   0x0014 -> GPU Fan (ATKACPI 0x00110014)
    ///   0x0031 -> Mid/System Fan (ATKACPI 0x00110031)
    /// Each returns a fan speed percentage (0-100).
    /// </summary>
    public void Read(ushort[] registers, byte[] data)
    {
        Trace.Assert(registers.Length <= data.Length,
            "data buffer length has to be greater or equal to the registers array length");

        for (int i = 0; i < registers.Length; i++)
        {
            uint deviceId = AtkacpiDeviceIdBase | registers[i];
            int value = DstsGet(deviceId);

            // ATKACPI returns value + 65536 offset; GetFan logic from G-Helper
            if (value < 0)
            {
                value += 65536;
            }

            data[i] = (byte)Math.Clamp(value, 0, 100);
        }
    }

    private int DstsGet(uint deviceId)
    {
        byte[] args = new byte[8];
        BitConverter.GetBytes(deviceId).CopyTo(args, 0);

        byte[] acpiBuf = new byte[8 + args.Length];
        byte[] outBuffer = new byte[16];

        BitConverter.GetBytes(DstsMethodId).CopyTo(acpiBuf, 0);
        BitConverter.GetBytes((uint)args.Length).CopyTo(acpiBuf, 4);
        Array.Copy(args, 0, acpiBuf, 8, args.Length);

        bool success = DeviceIoControl(
            _handle,
            ControlCode,
            acpiBuf,
            (uint)acpiBuf.Length,
            outBuffer,
            (uint)outBuffer.Length,
            out _,
            IntPtr.Zero);

        if (!success)
        {
            return -1;
        }

        return BitConverter.ToInt32(outBuffer, 0) - 65536;
    }

    public void Dispose()
    {
        if (!_disposed)
        {
            _disposed = true;
            _handle?.Dispose();
        }
    }

    [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
    private static extern SafeFileHandle CreateFile(
        string lpFileName,
        uint dwDesiredAccess,
        uint dwShareMode,
        IntPtr lpSecurityAttributes,
        uint dwCreationDisposition,
        uint dwFlagsAndAttributes,
        IntPtr hTemplateFile);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool DeviceIoControl(
        SafeFileHandle hDevice,
        uint dwIoControlCode,
        byte[] lpInBuffer,
        uint nInBufferSize,
        byte[] lpOutBuffer,
        uint nOutBufferSize,
        out uint lpBytesReturned,
        IntPtr lpOverlapped);
}
