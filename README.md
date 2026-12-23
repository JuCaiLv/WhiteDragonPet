# 霜璃 · Windows 独立桌宠 1.4

## 下载与运行

**[下载 Windows 64 位便携版（ZIP，约 10.9 MB）](https://github.com/JuCaiLv/WhiteDragonPet/releases/latest/download/WhiteDragonPet-Win64.zip)** · [查看版本说明和校验值](https://github.com/JuCaiLv/WhiteDragonPet/releases/latest)

适用于 Windows 10 或 11（64 位），需要 .NET Framework 4.8。解压到可写文件夹，双击 `WhiteDragonPet.exe` 即可运行。程序未签名，无需安装或登录。右键角色或托盘图标可调整动作、表情和显示设置。

更新时请先退出霜璃，替换程序并保留原目录中的 `settings.ini`，以沿用偏好和好感度。

## 动作与表情

[篮球舞和嫌弃摆手 60 FPS 预览](preview/v14/moves.mp4) · [嫌弃脸特写](preview/v14/reaction.png)

右键“动作”选择“篮球舞”或“嫌弃摆手”。两项也会低频参与随机待机。“表情”中可单选“嫌弃脸”。

src/Routines.cs 编排两套动作。篮球舞有 12 次弹跳，换手时用遮挡表现球穿过长裙和前腿的路径。运球时根据掌心位置求球心和落点。转身使用四个补绘角度，随着肩、胯和手腕运动，逐帧查看时能看到角度切换。侧身和背身时暂时收起表情气泡。src/RoutineChecks.cs 检查接球时机、落点、画面边缘和嫌弃脸。

新素材使用内置图像工具制作，保存了[转身图](art/turn.png)和[提示词](art/turn.txt)，以及[嫌弃脸](art/disgust.png)和[提示词](art/disgust.txt)。

[双手律动 60 FPS 预览](preview/v13/dance.mp4)

右键角色后选择“动作 → 双手律动”。该动作参考用户提供的 GIF 的 0.70 秒摆动节拍，角色仍使用霜璃原有素材。双手律动也加入了随机待机。

src/Choreography.cs 处理重心变化、肩髋反向运动和二次运动。src/Render.cs 中的 Joints 根据脸部目标解算肘腕位置。src/Rhythm.cs 检查 60 Hz 下的关节位移和 72 种打断衔接。预览视频使用程序同一套渲染代码，隐藏对话框以便查看身体动作。

[右下方示例](preview/head-0.png) · [左上方示例](preview/head-1.png) · [跳跃示例](preview/head-2.png)

六个方位以当前角色头部为基准。气泡从脸侧发丝处生长和收回。右键打开“表情特写”即可设置开关、七档直径、六个优先方向和预览。单独的“显示台词”控制文字。默认直径 248 px，首选左上。气泡跟随当前表情、头部倾斜和眨眼，使用独立的鼠标穿透窗口。位置和临时缩放由当前显示器的工作区决定，不回写优先方向和直径。

[左上特写示例](preview/portrait-left.png) · [左侧空间不足时自动换到右侧](preview/portrait-flip.png)

src/Portrait.cs 包含特写渲染、显示时间和窗口定位。src/Checks.cs 检查 20,160 组位置与尺寸组合、432 组动态尖端定位，并检查全部 18 张脸在弹出动画最大尺寸下的边缘。

更多交互方式见[操作说明](使用说明.txt)。自行编译可参考下方的编译与检查步骤。

- 可通过 export-video.ps1 在本地生成完整动作预览，视频由程序实际渲染器输出。
- [原有动作](preview/moves.png) 和 [原有 16 种表情](preview/faces.png) 可检查动作关键姿势和五官。
- [自动检查记录](preview/v14/test.txt) 记录逻辑检查与离屏分层窗口提交速率。数值会随机器和负载变化。
- WhiteDragonPreview.exe 是早期用来和三视图比对的静态预览，可独立保留。

## 制作与限制

用户确认的正面素材位于 art/candidates/front-v1.png，参考图副本为 art/reference/gpt.png。使用内置图像生成工具制作的附加纹理和提示词在 art 目录。素材用于 2D 分层骨骼动画。通过肩、肘、腕的变换和投影、翼根旋转、曲线尾巴及身体各区域的权重实现动作。默认形象为正面。回头动作使用头部偏转和眼神示意，无法自由旋转视角。背手轻晃调整成双手在身前的拢袖轻晃。

## 编译与检查

使用 64 位 Windows 的 .NET Framework 4.8、PowerShell 和随系统安装的 C# 编译器。先退出正在运行的程序，再在项目根目录执行。

```powershell
.\build.ps1
Start-Process -FilePath .\WhiteDragonPet.exe -ArgumentList '--test' -WindowStyle Hidden -Wait
Start-Process -FilePath .\WhiteDragonPet.exe -ArgumentList '--smoke 510' -WindowStyle Hidden -Wait
Start-Process -FilePath .\WhiteDragonPet.exe -ArgumentList '--smoke 860' -WindowStyle Hidden -Wait
```

测试在 preview 文件夹写入报告。普通运行不会调用外部工具。若需要重新编码视频，可通过 python -m pip install --target .\tools\encoder imageio-ffmpeg 准备 FFmpeg，再运行 .\export-video.ps1。仅导出新增动作可用 .\export-video.ps1 -NewMoves -VideoPath preview\v14\moves.mp4。art 中包含内置工具使用的提示词 [主立绘](art/candidates/front-v1.prompt.txt)、[表情](art/expressions.txt)、[手臂](art/limbs.txt)、[尾巴](art/tail.txt)。
