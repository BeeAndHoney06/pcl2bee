# 开发者名单配置

编辑同目录的 `devinfo.json`，在 `developers` 数组中添加或删除开发者。文件使用 UTF-8 编码。

```json
{
  "developers": [
    {
      "name": "开发者名字",
      "description": {
        "zh-CN": "中文简介",
        "en-US": "English introduction",
        "default": "其他语言使用的简介"
      },
      "bilibili": "",
      "github": "",
      "website": ""
    }
  ]
}
```

- `name` 和 `description` 均支持普通字符串或语言代码到文本的对象。
- 支持的界面语言：`zh-CN`、`zh-TW`、`en-US`、`en-GB`、`ja-JP`、`es-ES`、`fr-FR`。
- 多语言文本按当前语言、语言前缀（如 `en`）、`default`、`en-US`、`zh-CN`、第一个非空翻译的顺序回退。
- 未填写姓名的条目不会显示。请为每位开发者填写姓名和简介。
- `bilibili`、`github`、`website` 分别是三个主页按钮的完整 HTTP/HTTPS 链接。空值、缺失或不合法的链接会禁用对应按钮，不会跳转。
- 构建和发布会将 `devinfo.json` 复制到可执行文件所在目录，作为可独立修改的外部文件。运行时从可执行文件所在目录读取，而不是工作目录。
- 修改后离开“开发者名单”再进入即可刷新；切换界面语言时也会重新读取。
- JSON 支持注释和尾随逗号；读取失败时页面会提示检查文件，不会自动覆盖配置。