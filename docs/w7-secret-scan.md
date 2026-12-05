# 7-апта: Git тарихындағы құпияларды тексеру

Күні: 05.12.2026 17:42  
Тексерілген commit саны: 15

| Тексеру | Табылды |
|---|---|
| Нақты Admin құпиясөзі (user-secrets мәні) | жоқ |
| secrets.json файлы | жоқ |
| AdminUser:Password мәні жазылған | жоқ |
| Connection string ішіндегі Password= | ⚠ 1 рет |
| API кілті / токен (sk-, ghp_, AKIA) | жоқ |
| .db дерекқор файлы commit-те | жоқ |

Табылған жолдар (қолмен тексеру үшін):
- Connection string ішіндегі Password=: `+const password = process.env.ADMIN_PASSWORD;`

Қорытынды: сәйкестік бар — жолдарды қолмен тексеру керек

Репозиторийде болмауы керек файлдар (git ls-files): жоқ
