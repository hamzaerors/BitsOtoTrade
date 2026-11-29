# Doğrulama Makbuzu Şeması

Yol: `ai-tools/.temp/feature-plans/<slug>/verify-receipt.json` (git dışı).

```json
{
  "schema": "bitsoto-verify-receipt/v1",
  "slug": "DEV-0003-risk-kapisi",
  "branch": "is/DEV-0003-risk-kapisi",
  "base": "<taban SHA>",
  "task_sha": "<HEAD SHA>",
  "tree": "<git rev-parse HEAD^{tree}>",
  "patch_id": "<git diff <taban>..HEAD | git patch-id --stable>",
  "files": ["src/...", "tests/..."],
  "code_diff": true,
  "commands": [
    {"name": "dotnet build", "exit": 0, "summary": "0 uyarı, 0 hata"},
    {"name": "dotnet test", "exit": 0, "summary": "toplam 42, geçen 42, başarısız 0, atlanan 0"}
  ],
  "review": {"skill": "bitsoto-code-review", "critical": 0, "warnings": 1},
  "knowledge_impact": "resolved",
  "decision": "teslim-edilebilir",
  "created_at": "YYYY-MM-DDTHH:mm:ss"
}
```

Birleştirme ve yama teslimi, makbuzdaki `patch_id` güncel değişiklikle eşleşmiyorsa yapılmaz.
