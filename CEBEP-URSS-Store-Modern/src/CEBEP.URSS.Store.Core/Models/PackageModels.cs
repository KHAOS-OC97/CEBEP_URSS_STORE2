using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace CEBEP.URSS.Store.Core.Models;

public enum PackageKind
{
    Archive,
    Files
}

public enum PackageState
{
    Absent,
    Verified,
    Incomplete
}

public record PackageMember(
    string Name,
    string Entry,
    string Sha256
);

public record Package(
    string Id,
    string Title,
    string Vendor,
    string Tag,
    string Detail,
    string Folder,
    PackageKind Kind,
    string Url,
    string ArchiveSha,
    string Base,
    IReadOnlyList<PackageMember> Members
);

public record PackageInstallResult(
    bool Success,
    string Message,
    int FilesInstalled,
    PackageState State
);

public static class PackageCatalog
{
    public static IReadOnlyList<Package> All { get; } = new List<Package>
    {
        new Package(
            Id: "agility",
            Title: "Direct3D 12 Agility SDK 1.620.2",
            Vendor: "Microsoft",
            Tag: "DIRECTX 12",
            Detail: "Componente Direct3D 12 usado por aplicações e jogos que adotam o Agility SDK.",
            Folder: "D3D12",
            Kind: PackageKind.Archive,
            Url: "https://api.nuget.org/v3-flatcontainer/microsoft.direct3d.d3d12/1.620.2/microsoft.direct3d.d3d12.1.620.2.nupkg",
            ArchiveSha: "",
            Base: "",
            Members: new List<PackageMember>
            {
                new("D3D12Core.dll", "build/native/bin/x64/D3D12Core.dll", "70a6d47d335b4a15180544c01a35b84474522a369dc582d85fe057313a3aeaa0"),
                new("LICENSE.txt", "LICENSE.txt", "c30b054818f141f016901bbb6260069bed3bdb0ee30bbad52f389258ec1a50af")
            }
        ),
        new Package(
            Id: "sdl",
            Title: "SDL3 3.4.20",
            Vendor: "SDL",
            Tag: "CONTROLES",
            Detail: "Biblioteca de janela, entrada e controle para jogos compatíveis.",
            Folder: "",
            Kind: PackageKind.Archive,
            Url: "https://github.com/libsdl-org/SDL/releases/download/release-3.4.20/SDL3-3.4.20-win32-x64.zip",
            ArchiveSha: "",
            Base: "",
            Members: new List<PackageMember>
            {
                new("SDL3.dll", "SDL3.dll", "66844f10251cc1c10619ed5d8e4e3224f564900ee6d69ba87d63de782addae40"),
                new("sdl3-license.txt", "LICENSE.txt", "1c040b8271b37e5076359f8fd54240e371114112924d2df81ef87c7d6a1dfdfd")
            }
        ),
        new Package(
            Id: "dlss",
            Title: "NVIDIA DLSS 310.9.16",
            Vendor: "NVIDIA",
            Tag: "RTX",
            Detail: "Upscaling DLSS para placas GeForce RTX compatíveis.",
            Folder: "dlss",
            Kind: PackageKind.Files,
            Url: "",
            ArchiveSha: "",
            Base: "https://github.com/NVIDIA/DLSS/raw/9981c6350dc58c0ce21f024fd65e31e851c31689/lib/Windows_x86_64/rel",
            Members: new List<PackageMember>
            {
                new("nvngx_dlss.dll", "", "d00b5b0ab29c3ca101b70c3a5ecb3a01b7ef33766a3383a28a18623083e6123e")
            }
        ),
        new Package(
            Id: "dlss-rr",
            Title: "NVIDIA DLSS Ray Reconstruction 310.9.16",
            Vendor: "NVIDIA",
            Tag: "RTX",
            Detail: "Redução de ruído em reflexos e iluminação com Ray Reconstruction.",
            Folder: "dlss",
            Kind: PackageKind.Files,
            Url: "",
            ArchiveSha: "",
            Base: "https://github.com/NVIDIA/DLSS/raw/9981c6350dc58c0ce21f024fd65e31e851c31689/lib/Windows_x86_64/rel",
            Members: new List<PackageMember>
            {
                new("nvngx_dlssd.dll", "", "b49435ae346f227feafe7bbe937d88277ea0ee7323975ec06488f377fdb46cee")
            }
        ),
        new Package(
            Id: "dlss-latewarp",
            Title: "NVIDIA Reflex 2 Frame Warp 310.7",
            Vendor: "NVIDIA",
            Tag: "RTX / OPCIONAL",
            Detail: "Recurso experimental opcional para reduzir latência de entrada em placas RTX compatíveis.",
            Folder: "dlss",
            Kind: PackageKind.Files,
            Url: "",
            ArchiveSha: "",
            Base: "https://github.com/skuza-oss/vodka-runtimes/releases/download/latewarp-310.7",
            Members: new List<PackageMember>
            {
                new("nvngx_latewarp.dll", "", "4cd075c1602458f731480db39c8c84965fb15c36e77c5ecc3304a6c199a893d2")
            }
        ),
        new Package(
            Id: "dlss-nr",
            Title: "DLSS 5 Neural Rendering 310.9.16",
            Vendor: "NVIDIA",
            Tag: "RTX 50 / EXPERIMENTAL",
            Detail: "Variante assinada pela NVIDIA para RTX 50. Experimental e específica para aplicações compatíveis.",
            Folder: "dlss",
            Kind: PackageKind.Archive,
            Url: "https://github.com/ShyVortex/dlss-unlocked/releases/download/NR-v0.10.11/dlss-unlocked-standalone-NR-v0.10.11.zip",
            ArchiveSha: "ccdaeed76f8a1cf4247909b11635b79aa23a727012a7baf867c8b4796f7488e4",
            Base: "",
            Members: new List<PackageMember>
            {
                new("nvngx_dlssnr.dll", "OptiScaler/streamline/nvngx_dlssnr.dll", "2bc19bc09a7b89dd44f73e2ac0108fcc586e2154bdd0830f242f4f040e28789f")
            }
        ),
        new Package(
            Id: "dlss-nr-compat",
            Title: "DLSS 5 Neural Rendering 310.9.16",
            Vendor: "NVIDIA / openNR",
            Tag: "RTX 20/30/40 / EXPERIMENTAL",
            Detail: "Variante openNR não assinada para RTX 20, 30 e 40. Experimental; não instalar junto à variante RTX 50.",
            Folder: "dlss-nr-compat",
            Kind: PackageKind.Archive,
            Url: "https://github.com/ShyVortex/dlss-unlocked/releases/download/NR-v0.10.11/dlss-unlocked-standalone-NR-v0.10.11.zip",
            ArchiveSha: "ccdaeed76f8a1cf4247909b11635b79aa23a727012a7baf867c8b4796f7488e4",
            Base: "",
            Members: new List<PackageMember>
            {
                new("nvngx_dlssnr.dll", "nvngx_dlssnr.dll", "cdfa6c1ec784867182164c7836f324f087b5c9f374d0c9fe46f54999feabf3ed")
            }
        ),
        new Package(
            Id: "dlss-int8",
            Title: "DLSS INT8 Accelerator 0.4.3-bugfix2",
            Vendor: "Comunidade",
            Tag: "RTX 20/30 / AVANÇADO",
            Detail: "Acelerador complementar de frame generation para RTX 20 e 30; componente avançado.",
            Folder: "dlss-int8",
            Kind: PackageKind.Archive,
            Url: "https://github.com/sdli1995/dlssg_for_sm86/releases/download/0.4.3-bugfix2/dlssg-release-0.4.3-bugfix2-x64.zip",
            ArchiveSha: "032735c063d372d52961ca4583d449fa2f800be74d5d6373da3ee9b574bc0860",
            Base: "",
            Members: new List<PackageMember>
            {
                new("dlssg_sm86.dll", "version.dll", "898190fe1521027cd6b3a2a881a2558a993be7dbf9c94ec90c6128e36f634a56"),
                new("dlssg_sm86/backend/sm86_backend.dll", "dlssg_sm86/backend/sm86_backend.dll", "2e73ff16db16cf75bd9aecfdbe918520c112db4595572602bab0be311e472fdb"),
                new("dlssg_sm86/kernels/fg_kernels.dll", "dlssg_sm86/kernels/fg_kernels.dll", "1b98a185873edefbfac0fbc2874b1da85289b84c963d340f87c7cc5e7eaff7b3"),
                new("dlssg_sm86/runtime/nvngx_dlssg.dll", "dlssg_sm86/runtime/nvngx_dlssg.dll", "cadee1aa6db3907babdc3285da2aebc4553d92b89c38ba3eae8abd8bba1bea72"),
                new("dlssg_sm86/sr/nvngx_dlss.dll", "dlssg_sm86/sr/nvngx_dlss.dll", "858ccff96360c3098db9264cd6f13d04a027e09b6ce7ad5bbc297570e824b4f2"),
                new("dlssg_sm86/sr/sr_kernels.dll", "dlssg_sm86/sr/sr_kernels.dll", "da77fb2ee39137145545511b68a179c85942b32615ddc615dcc4807a9c48801c"),
                new("dlssg_sm86/rr/nvngx_dlssd.dll", "dlssg_sm86/rr/nvngx_dlssd.dll", "8be37e0da7a04852a84e45315f7d231ca59a3c3c71f6b4ea9680e883966b3cbf"),
                new("dlssg_sm86/rr/rr_kernels.dll", "dlssg_sm86/rr/rr_kernels.dll", "66450c1e516c8341323adb95eb4b872b8165ee6bec0edc0c7919368c94d4cc7a"),
                new("THIRD_PARTY_NOTICES.txt", "THIRD_PARTY_NOTICES.txt", "4963071aad4988b4b2323a35eb36ae0fbb23faba3d50be03cf0d85313f5206b9")
            }
        ),
        new Package(
            Id: "fsr",
            Title: "AMD FidelityFX 2.4.0",
            Vendor: "AMD",
            Tag: "AMD / DIRECTX 12",
            Detail: "Upscaling FSR e frame generation em jogos que oferecem suporte.",
            Folder: "fsr",
            Kind: PackageKind.Files,
            Url: "",
            ArchiveSha: "",
            Base: "https://github.com/GPUOpen-LibrariesAndSDKs/FidelityFX-SDK/raw/7539ae8b6568ad29ed78a753404351daf3b5cca7/Kits/FidelityFX/signedbin",
            Members: new List<PackageMember>
            {
                new("amd_fidelityfx_loader_dx12.dll", "", "e2191d3c0828be45eb8affd4e3ec0378f2293adc345b772a7170edcf3b021ecb"),
                new("amd_fidelityfx_upscaler_dx12.dll", "", "aad4fccccb29084a655f9a4f9f613bd22c8c03fb4a0f8840148cc6543b4ccace"),
                new("amd_fidelityfx_framegeneration_dx12.dll", "", "e6843252f58b0341a0d80f6a20bc0d840643ee95bc48c22cac08745344577bb6")
            }
        ),
        new Package(
            Id: "xess",
            Title: "Intel XeSS 3.0.2",
            Vendor: "Intel",
            Tag: "UPSCALE / FRAME GEN",
            Detail: "Upscaling XeSS e frame generation para hardware e jogos compatíveis.",
            Folder: "xess",
            Kind: PackageKind.Archive,
            Url: "https://github.com/intel/xess/releases/download/v3.0.2/XeSS_SDK_3.0.2.zip",
            ArchiveSha: "88b8a373f30e33f3558a77a93e634f11b8132fc3047ea1a8edeead32b8471990",
            Base: "",
            Members: new List<PackageMember>
            {
                new("libxess.dll", "bin/libxess.dll", "251659dd84a3e84de67c886a4186e01f3eca49b00641906fe38bb6b807e5d5b7"),
                new("libxess_fg.dll", "bin/libxess_fg.dll", "ec5e0c65e075570c6ede72618bb666d0be0c2e10b2ea9762c0fe8cb8e375ab27"),
                new("libxell.dll", "bin/libxell.dll", "d2030dcd694fda8f2ec7e044b13e6db8f0b56d4ba9113a5efad334e3f3ded8c7"),
                new("LICENSE.txt", "LICENSE.txt", "784be42c39a4a4d03cf85d88e15e59d75828fca773ce45b8dbfffbd7eaf208df")
            }
        ),
        new Package(
            Id: "streamline",
            Title: "NVIDIA Streamline 2.14.16",
            Vendor: "NVIDIA",
            Tag: "DLSS / REFLEX",
            Detail: "Camada de integração para DLSS Frame Generation e NVIDIA Reflex.",
            Folder: "streamline",
            Kind: PackageKind.Archive,
            Url: "https://github.com/NVIDIA-RTX/Streamline/releases/download/v2.14.16/streamline-sdk-v2.14.16.zip",
            ArchiveSha: "32041e51db0cab709a271b72a352281b690c2abbd669a827809401a5dd23956b",
            Base: "",
            Members: new List<PackageMember>
            {
                new("sl.interposer.dll", "bin/x64/sl.interposer.dll", "b1d7395aebd7b9722841d64dcf7433680020b6a8e421f851c16d5ba0c2182edf"),
                new("sl.common.dll", "bin/x64/sl.common.dll", "38eea3b4209afc455636ea372b5933d65fcc13becec6c84d101dcfc4d8648f75"),
                new("sl.dlss_g.dll", "bin/x64/sl.dlss_g.dll", "3ed9538df724993bea8a050195a6a78b9c8c8a566d5b05ade477aab3c390e90f"),
                new("sl.reflex.dll", "bin/x64/sl.reflex.dll", "443577e869352436ff7ec8f4d9c90418d3e95368436ce219261e0f4f07a38122"),
                new("sl.pcl.dll", "bin/x64/sl.pcl.dll", "5698c38e722318681f215c9fe68e45b9bedd51378acc699d8eee26e961e57770"),
                new("nvngx_dlssg.dll", "bin/x64/nvngx_dlssg.dll", "8d59d49b36410dd6b62fef2503a5871d347415bd85d943fa0848563a95dd50c7")
            }
        ),
        new Package(
            Id: "mfg",
            Title: "Universal MFG-Unlocker 1.7.3",
            Vendor: "Comunidade",
            Tag: "RTX 20/30/40 / AVANÇADO",
            Detail: "Desbloqueio de frame generation em certas configurações RTX. Alteração avançada e não oficial.",
            Folder: "mfg",
            Kind: PackageKind.Archive,
            Url: "https://github.com/dashdogy/MFG-Unlocker/releases/download/v1.7.3/MFGUnlocker-v1.7.3.zip",
            ArchiveSha: "004a22747fd00aa0ea906b5d9a6f2f7ef35578631b7f3849da73cba811cd1222",
            Base: "",
            Members: new List<PackageMember>
            {
                new("MFGUnlocker.dll", "MFGUnlocker.dll", "ae31d1d40ad47c017e7a61c94b40ee828475ebc544bf4a84711c70b7fa46db7c")
            }
        )
    };

    public static Package? GetById(string id) => All.FirstOrDefault(p => p.Id == id);
}