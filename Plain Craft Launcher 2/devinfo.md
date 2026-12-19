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
- `devinfo.json` 仅作为源码中的配置文件，构建时以内嵌资源 `PCL.devinfo.json` 打包到程序内部，不复制到输出或发布目录。运行时直接读取内嵌资源，不会在用户计算机上生成或释放该文件，也不会读取外部同名文件。
- 修改名单后需要重新构建、发布程序；切换界面语言时会重新读取内嵌名单并显示对应翻译。
- JSON 支持注释和尾随逗号；读取失败时页面会显示错误提示，不会创建或覆盖外部文件。