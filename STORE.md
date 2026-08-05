# TapTerm 上架 Windows Store（MSIX）

> 命令行即可打包。Store 提交需要你的 Partner Center 账号；最终签名由 Store 在发布时完成。

## 0. 一次性：生成 logo 占位（已有 assets/，可跳过；换真实美术后重跑）

```powershell
pwsh -File msix/gen-assets.ps1
```

## 1. 打包：生成未签名 `msix/TapTerm.msix`

```powershell
pwsh -File msix/build-msix.ps1
```

脚本做的事：`dotnet publish`（self-contained, x64）→ 拷贝 `AppxManifest.xml` + assets → `makepri` 生成 resources.pri → `makeappx pack` → `msix/TapTerm.msix`。

## 2. 上架 Store（推荐路径）

1. **Partner Center** → 新建应用 → 预留应用名「TapTerm」（需开发者账号，个人约 $19 一次）。
2. 应用 → 产品标识，拿到三个值：
   - `Package ID` / `Identity Name`（如 `12345You.TapTerm`）
   - `Publisher`（一长串 `CN=...`）
   - `Package Family Name`（信息用）
3. 把上面两个填进 `msix/Package.appxmanifest` 的 `<Identity Name="..." Publisher="..." />`（替换默认的 `TapTerm` / `CN=ccqin`）。
4. 重跑 `build-msix.ps1` 生成带正确 Identity 的 `.msix`。
5. Partner Center → 提交 → 包 → 上传 `TapTerm.msix`（**Store 会自己签名**，你不用自签）。
6. 填上架信息（描述、截图、定价、年龄等）→ 提交审核。

## 3. 本地自签安装（不进 Store，仅自测）

Store 签名由平台完成；本地侧载需自签且证书 Subject 必须匹配清单 `Publisher`（默认 `CN=ccqin`）：

```powershell
# 管理员 PowerShell
$sdk = "C:\Program Files (x86)\Windows Kits\10\bin\10.0.26100.0\x64"

# 1) 自签证书（Subject 与清单 Publisher 一致）
$cert = New-SelfSignedCertificate -Type Custom -Subject "CN=ccqin" `
        -KeyUsage DigitalSignature -FriendlyName "TapTerm self-sign" `
        -CertStoreLocation "Cert:\CurrentUser\My" -TextExtension @("2.5.29.37={text}1.3.6.1.5.5.7.3.3","2.5.29.19={text}")

# 2) 导出 pfx（设个密码）
$pfx = "$env:TEMP\TapTerm.pfx"
$pw = ConvertTo-SecureString -String "tapterm123" -Force -AsPlainText
Export-PfxCertificate -cert $cert -FilePath $pfx -Password $pw | Out-Null

# 3) 签名 msix
& "$sdk\signtool.exe" sign /fd SHA256 /a /f $pfx /p tapterm123 msix\TapTerm.msix

# 4) 信任证书（安装到「受信任的根」与「受信任人」）后双击 msix 安装
```

> 安装后若提示「无法安装」，多半是证书未受信任或 Publisher 与证书 Subject 不一致。

## 已知约束（打包相关）

- **仅 x64**（EasyWindowsTerminalControl 限 x64）。清单已写死 `ProcessorArchitecture="x64"`。
- **self-contained**：包较大（含 .NET 10 运行时），但目标机无需装运行时。
- **`cmd /c` / 原生依赖**：pi 等 npm CLI 的 `cmd /c` 包装、EWTC 的原生 DLL 都已随发布产物打进包内，无需额外处理。
- API key：GUI 进程需继承用户环境变量；**从 Store 安装的 MSIX 同样从用户环境变量取 key**（Store 安装不会带来额外的沙箱限制，因为是 runFullTrust）。

## 文件

```
msix/
  Package.appxmanifest   清单（上架前改 Identity）
  gen-assets.ps1         生成占位 logo
  build-msix.ps1         打包脚本
  assets/                logo（占位，可替换）
  _staging/              发布暂存（git 忽略）
  TapTerm.msix           产物（git 忽略）
```
