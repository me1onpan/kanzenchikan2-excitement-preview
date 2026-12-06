# KanzenChikan2 Excitement Preview

[![License](https://img.shields.io/github/license/me1onpan/kanzenchikan2-excitement-preview)](LICENSE)

《完全痴○2》的 BepInEx 6 插件，使用指令前就能预览本回合兴奋程度的增量或减量。

[English](README.md) | **简体中文**

KanzenChikan2 Excitement Preview 是《完全痴○2》（KanzenChikan2）的 BepInEx 插件。把鼠标指针移到指令上，就能看到使用这个指令后本回合兴奋程度会增加多少。移到「警戒周围」上时，显示的是兴奋程度会下降多少。程序集名为 `KC2ExcitementPreview`。

本插件面向成人游戏，仅供 18 岁以上的玩家使用。目前只在 Ver1.1 的「单人痴汉」路线上验证过，其他版本和「集体痴汉」路线还没有验证。

## 特性

- **兴奋度条上的预览段。** 紧接当前填充显示一段半透明、呼吸闪烁的预览段。预览段的长度对应本回合的增量，超出条顶的部分截断。
- **预览数值。** 在游戏自带的兴奋程度数值后追加 `+N`，颜色与原数值一致。
- **增量计算。** 计入激烈程度，扣除会被新指令替换掉的生效中指令，并按当前兴奋程度上限截断。
- **警戒周围的减量。** 减量等于 100 除以整体强度，最多降到 0。兴奋度条上警戒周围会扣掉的那段填充变暗并呼吸闪烁，数值后显示 `-N`。
- **热键开关。** 按 <kbd>F8</kbd> 开启或关闭预览，按键可以在配置中修改。

## 安装

目前还没有发布预编译版本，需要从源码构建。

### 环境要求

| 依赖 | 版本 | 说明 |
| --- | --- | --- |
| 《完全痴○2》 | Ver1.1 | 其他版本未经验证 |
| [BepInEx](https://builds.bepinex.dev/projects/bepinex_be) | `6.0.0-be.793` | 选择 `BepInEx-Unity.IL2CPP-win-x64` |
| [.NET SDK](https://dotnet.microsoft.com/download/dotnet/10.0) | 10 | 构建插件和运行测试都需要，测试项目的目标框架是 .NET 10 |

### 步骤

1. **安装 BepInEx。** 把 BepInEx 压缩包解压到 `KanzenChikan2.exe` 所在的游戏目录。启动一次游戏，进入标题画面后关闭。这一步会生成构建所需的 `BepInEx/interop`。

2. **获取源码。**

   ```sh
   git clone https://github.com/me1onpan/kanzenchikan2-excitement-preview.git
   cd kanzenchikan2-excitement-preview
   ```

3. **指定游戏目录。** 在仓库根目录创建 `local.props`，把 `GameDir` 设为 `KanzenChikan2.exe` 所在的目录：

   ```xml
   <Project>
     <PropertyGroup>
       <GameDir>C:\path\to\KanzenChikan2</GameDir>
     </PropertyGroup>
   </Project>
   ```

4. **构建。** 构建会把插件复制到 `BepInEx/plugins/KC2ExcitementPreview/`。

   ```sh
   dotnet build src/KC2ExcitementPreview
   ```

## 使用

启动游戏，进入猥亵环节。把鼠标指针移到某个指令上，兴奋度条上就会出现预览段，数值后面会显示 `+N`。移到警戒周围上时，数值后面显示 `-N`。指针移开后预览消失。

只有点下后会使用的指令才有预览。点下生效中的指令会将其解除，所以指针移到这类指令上时不显示预览。

## 配置

装好插件后首次启动游戏，BepInEx 会生成配置文件 `BepInEx/config/kanzenchikan2.excitement-preview.cfg`。

| 选项 | 默认值 | 说明 |
| --- | --- | --- |
| `Enabled` | `true` | 是否显示预览，按热键会切换这个值。 |
| `ToggleKey` | `F8` | 切换预览显示的热键，填写 [Input System 键名](https://docs.unity3d.com/Packages/com.unity.inputsystem@1.11/api/UnityEngine.InputSystem.Key.html)。设为 `None` 可禁用热键。 |

## 常见问题

**其他游戏版本或「集体痴汉」路线能用吗？**

还没有验证。插件在运行时读取游戏的指令数据，所以可能可以用。如果你试过，欢迎在 issue 中反馈结果。

**支持禁止高潮命令吗？**

可能支持。插件按游戏当前的上限截断增量，禁止高潮命令会把上限设为 800。这个情形还没有验证。

**为什么整体强度越高，警戒周围的减量越小？**

游戏用 100 除以整体强度计算减量。整体强度为 0.5x 时减 200，1.0x 时减 100，2.0x 时减 50，但最多降到 0。游戏教程也写明，整体强度越低，警戒周围的兴奋程度减量越大。

**为什么玩具等指令预览的增量是 0？**

玩具、性交、脱衣、装饰类等指令在使用的那一回合不会带来增量，从下一回合起才会增加兴奋程度。预览遵循这一规则。

## 获取帮助

Bug 报告和功能请求：[GitHub Issues](https://github.com/me1onpan/kanzenchikan2-excitement-preview/issues)

## 参与贡献

欢迎提交 Pull Request。开发环境按[安装](#安装)一节准备即可。增量计算在 `KC2ExcitementPreview.Core` 中。这个项目不依赖游戏，有自己的单元测试：

```sh
dotnet test
```

## 许可证

[MIT](LICENSE) © 2026 Melonpan
