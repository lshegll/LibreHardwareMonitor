// This Source Code Form is subject to the terms of the Mozilla Public License, v. 2.0.
// If a copy of the MPL was not distributed with this file, You can obtain one at http://mozilla.org/MPL/2.0/.
// Copyright (C) LibreHardwareMonitor and Contributors.
// All Rights Reserved.

using System.Collections.Generic;

namespace LibreHardwareMonitor.Hardware.Motherboard.Lpc.EC;

/// <summary>
/// ASUS laptop embedded controller access via ATKACPI driver.
/// Reads fan speeds from ASUS ROG/TUF/Zephyrus laptops using the same
/// ACPI interface as G-Helper and Armoury Crate.
/// </summary>
public class AtkacpiEmbeddedController : EmbeddedController
{
    public AtkacpiEmbeddedController(IEnumerable<EmbeddedControllerSource> sources, ISettings settings)
        : base(sources, settings)
    { }

    protected override IEmbeddedControllerIO AcquireIOInterface()
    {
        return new AtkacpiEmbeddedControllerIO();
    }
}
