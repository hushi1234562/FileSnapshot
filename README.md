# FileSnapshot

**文件快照对比工具** —— 为文件夹创建快照，与当前目录对比，快速找出缺失、新增或修改的文件。

---

## ✨ 功能特性

| 功能 | 说明 |
|------|------|
| 📸 创建快照 | 记录文件夹内所有文件的名称、路径、大小、修改时间 |
| 🔐 SHA256 校验 | 可选内容哈希，精确检测文件变化（即使大小相同） |
| 🔍 差异对比 | 对比快照与当前目录，识别缺失/新增/修改的文件 |
| 🌲 双视图模式 | 表格视图 + 树形视图，支持层级缩进和颜色区分 |
| 🔎 实时搜索 | 搜索框带占位符提示，支持文件名/路径实时过滤 |
| 💊 恢复中心 | 专门窗口显示缺失文件，支持导出 CSV 清单 |
| 🖼️ 系统图标 | 自动显示文件/文件夹的 Windows 系统图标 |
| ⚡ 跳过系统目录 | 自动跳过 `System Volume Information` 等无权限目录，扫描不崩溃 |

---

## 🛠 技术栈

- .NET 8
- WPF (Windows Presentation Foundation)
- SQLite (本地数据库)
- CommunityToolkit.Mvvm

---

## 📁 项目结构

```
FileSnapshot/
├── FileSnapshot.Core/          # 核心类库
│   ├── FileRecord.cs           # 文件记录模型
│   ├── DiffResult.cs           # 差异结果模型
│   ├── DiffService.cs          # 差异对比服务
│   ├── ScannerService.cs       # 文件扫描服务
│   └── HashService.cs          # SHA256 哈希服务
├── FileSnapshot.Database/      # 数据层
│   └── SnapshotRepository.cs   # SQLite 数据操作
└── FileSnapshot.UI/            # WPF 界面
    ├── Converters/             # XAML 转换器
    ├── Models/                 # UI 模型
    ├── Views/                  # 窗口视图
    ├── MainWindow.xaml         # 主窗口
    └── RecoveryWindow.xaml     # 恢复中心窗口
```

---

## 🚀 快速开始

### 环境要求
- Windows 10/11
- .NET 8 SDK

### 运行项目

```bash
git clone <repository-url>
cd FileSnapshot
dotnet restore
dotnet run --project FileSnapshot.UI
```

### 发布独立 EXE

```bash
cd FileSnapshot.UI
dotnet publish -c Release -r win-x64 -p:PublishSingleFile=true -p:SelfContained=true -o ../Publish
```

生成文件位于 `Publish\FileSnapshot.UI.exe`，无需安装 .NET 运行时即可运行。

---

## 📖 使用说明

### 1. 创建快照

- 点击 **浏览** 选择目标文件夹
- 可选勾选 **校验文件内容 (SHA256)**
- 点击 **创建快照**，等待扫描完成

### 2. 查看快照

- 左侧列表选择历史快照
- 右侧自动显示文件列表
- 可切换 **表格视图** 或 **树形视图**

### 3. 对比差异

- 选择快照后，点击 **比较快照**
- 程序对比当前目录，显示缺失/新增/修改的文件
- 自动导出 CSV 报告

### 4. 恢复文件

- 点击 **恢复中心** 打开缺失文件窗口
- 可搜索、导出缺失文件清单

---

## 📂 数据存储

快照文件保存在：
```
%USERPROFILE%\Documents\FileSnapshot\
```

每个快照是一个独立的 `.db` 文件，命名格式：`{文件夹名}_{时间戳}.db`

---

## ⚠️ 常见问题

| 问题 | 说明 |
|------|------|
| 扫描整个盘符时提示访问被拒绝 | Windows 会在每个盘根目录自动创建 `System Volume Information` 等系统文件夹，程序已自动跳过，不影响正常文件扫描 |
| 扫描后文件数为 0 | 检查跳过逻辑是否误判了根目录，或递归函数是否提前退出 |
| 树形视图图标显示异常 | 需要检查 `FileIconConverter` 是否正确处理了文件和文件夹的区分 |

---

## 📄 许可证

MIT License
