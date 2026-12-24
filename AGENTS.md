# RimNote 项目协作约定

本文件只保留真正的硬边界，不锁死 UI、配色、布局、交互细节、文案或 README 形式——视觉与体验可随产品迭代自由演进，同步更新对应测试与文档即可。

## 日常开发与版本发布

- 日常在 `main` 开发和推送，只跑与改动相关的验证；普通修改与 push **不自动升级版本号、不打正式安装包、不触发 Release**。
- 只有用户明确要求发版时，才把已推送的 `main` 快进推到 `release` / `releasevX.Y.Z` / `release/vX.Y.Z`（仅仓库管理员 `LING-0001` 可触发）。正式编译、公证、安装包校验与发布都在 GitHub Actions 执行，已公开 Release 不可覆盖。
- 独立更新官网而不发新客户端时，通过 `NEXT_PUBLIC_SNAPSLOT_RELEASE_VERSION` 选用已公开版本并校验其清单与双端安装包；`SNAPSLOT_SOURCE_CHECK_ONLY=1` 仅用于源码预览，不可直接部署。
- 发布后如需同步 README 与媒体，直接回填到 `main` 即可（更新媒体后先提交图片再运行 `scripts/readme-build.py` 钉死图片提交哈希），不回写受保护的 release 分支。

## 品牌、兼容与公开边界

- 对外品牌为 **边签 · RimNote**，公开仓库 `LING-0001/RimNote`，官网 `https://rimnote.linglinglab.top/`。
- 内部目录、Bundle ID（`app.snapslot.desktop`）、可执行文件名与构建脚本保留 `snapslot` 兼容标识；macOS 应用名为 `RimNote.app`，Windows 显示名为 `RimNote`。
- 本项目是独立公开的纯本地桌面工具：无后端、不依赖私有 API 或内部库、不把私有密钥/参考素材/安装包提交进 Git；图标与品牌授权遵循 `BRANDING.md`。
- 官网静态阶段避免预写平台状态导致首帧闪动；双端共享 `apps/native-ui` 离线界面。

## Mac App Store 沙盒与签名边界

- 商店版通过 `scripts/build-macos.sh --app-store` 构建，以 `APP_STORE` 编译条件隔离官网更新检查与跨应用模拟按键，启用 App Sandbox 与用户选中文件只读权限，界面 CSP 禁止远程连接，隐私政策由 `apps/website/lib/privacy.json` 同源生成。
- Mac App Store 正式签名、打包（`runtime/ops/package-rimnote-app-store.py`）与上传提审仅在用户本机执行，证书、私钥、provisioning profile 与审核资料只留本机私有目录，绝不进入公开仓库或 CI。

## 隐私与验证底线

- 便签与离线 OCR 均在本机处理、不主动截屏、不上传便签内容；官网交互演示明确仅作用于当前页面；下载入口与系统要求保持真实。
- 区分已验证与未验证范围：浏览器 DOM 拖拽不等同于系统跨应用拖放，单端构建不等同于另一平台真机通过。
