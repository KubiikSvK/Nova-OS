# Source Register

The following sources were reviewed for this specification. Vendor documentation is authoritative for feature semantics and supported interfaces, but it is not proof of universal FPS improvement. URLs should be rechecked against the Windows build and driver versions targeted at implementation time.

## Microsoft — Windows graphics, gaming and storage

1. Windows 11 gaming overview: https://www.microsoft.com/windows/windows-11-pc-gaming
2. Optimizations for windowed games: https://support.microsoft.com/en-us/windows/hardware/display-graphics/optimizations-for-windowed-games-in-windows-11
3. Windows 11 feature requirements / DirectStorage requirements: https://learn.microsoft.com/windows/whats-new/windows-11-requirements
4. DirectStorage overview (Microsoft Game Development Kit): https://learn.microsoft.com/gaming/gdk/docs/features/console/storage/directstorage/directstorage-overview
5. Optimize drives / SSD TRIM: https://support.microsoft.com/en-us/windows/experience/storage-filemanagement/defragment-optimize-your-data-drives-in-windows

## Microsoft — memory and security

6. Introduction to page files: https://learn.microsoft.com/en-us/windows/client-management/introduction-page-file
7. RAMMap: https://learn.microsoft.com/en-us/sysinternals/downloads/rammap
8. Virtualization-based Security: https://learn.microsoft.com/en-us/windows-hardware/design/device-experiences/oem-vbs
9. Enable Memory Integrity / HVCI: https://learn.microsoft.com/en-us/windows/security/hardware-security/enable-virtualization-based-protection-of-code-integrity
10. Memory Integrity and VBS enablement: https://learn.microsoft.com/en-us/windows-hardware/design/device-experiences/oem-hvci-enablement
11. Microsoft Defender Antivirus exclusions overview: https://learn.microsoft.com/en-us/defender-endpoint/microsoft-defender-antivirus-exclusions-overview
12. Configure Defender exclusions: https://learn.microsoft.com/en-us/defender-endpoint/microsoft-defender-antivirus-exclusions-configure

## Microsoft — network and benchmarking

13. Performance in Network Adapters: https://learn.microsoft.com/en-us/windows-hardware/drivers/network/performance-in-network-adapters
14. Receive Side Scaling: https://learn.microsoft.com/en-us/windows-hardware/drivers/network/introduction-to-receive-side-scaling
15. Network adapter performance tuning: https://learn.microsoft.com/en-us/windows-server/networking/technologies/network-subsystem/net-sub-performance-tuning-nics
16. Windows 11 testing methodology: https://learn.microsoft.com/en-us/windows/deployment/performance-claims/testing-methodology
17. GameInput FAQ: https://learn.microsoft.com/en-us/gaming/gdk/docs/features/common/input/overviews/input-faq

## NVIDIA

18. NVIDIA Control Panel — Manage 3D Settings reference: https://www.nvidia.com/content/Control-Panel-Help/vLatest/en-us/mergedProjects/nv3d/Manage_3D_Settings_%28reference%29.htm
19. NVIDIA system latency optimization guide: https://www.nvidia.com/en-us/geforce/guides/system-latency-optimization-guide/
20. NVIDIA Reflex: https://www.nvidia.com/en-us/geforce/technologies/reflex/

## Microsoft — processor power management

26. Processor power management options overview: https://learn.microsoft.com/windows-hardware/customize/power-settings/configure-processor-power-management-options
27. Processor boost mode (`PERFBOOSTMODE`): https://learn.microsoft.com/en-us/windows-hardware/customize/power-settings/options-for-perf-state-engine-perfboostmode
28. Energy Performance Preference (`PerfEnergyPreference`): https://learn.microsoft.com/en-us/windows-hardware/customize/power-settings/options-for-perf-state-engine-perfenergypreference
29. Processor autonomous mode (`PerfAutonomousMode`): https://learn.microsoft.com/en-us/windows-hardware/customize/power-settings/options-for-perf-state-engine-perfautonomousmode
30. Power policy settings / Modern Standby plan constraints: https://learn.microsoft.com/en-us/windows/win32/power/power-policy-settings
31. Static configuration options for the performance state engine: https://learn.microsoft.com/en-us/windows-hardware/customize/power-settings/static-configuration-options-for-the-performance-state-engine

## AMD

21. Radeon Anti-Lag: https://www.amd.com/en/products/software/adrenalin/radeon-software-anti-lag.html
22. Configure Radeon Anti-Lag / Radeon Boost / Radeon Chill: https://www.amd.com/en/resources/support-articles/faqs/DH3-033.html
23. Configure Radeon Chill and Anti-Lag: https://www.amd.com/en/resources/support-articles/faqs/DH-033.html
24. AMD Drivers and Support: https://www.amd.com/en/support
25. Install AMD Ryzen chipset drivers: https://www.amd.com/en/resources/support-articles/faqs/CHIPSET-INSTALL.html

## Measurement tooling

32. Intel PresentMon capture application documentation: https://github.com/GameTechDev/PresentMon/blob/main/README-CaptureApplication.md

## Source review caveats

- Some Microsoft network adapter tuning articles are written for Windows Server. Their explanations of RSS, interrupt moderation and TCP auto-tuning are useful, but exact client defaults and supported settings must be validated on Windows 11 Pro.
- AMD/NVIDIA feature pages may include vendor-generated performance claims. Treat them as feature capability evidence, not independent benchmark proof.
- Driver control-panel options change over time. Do not hard-code UI labels or assumptions without checking the driver version.
- Documentation and capabilities change. Revalidate every source before implementation and pin a source-review date/version in the eventual catalog release.
