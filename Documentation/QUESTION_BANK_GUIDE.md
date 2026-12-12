# QUESTION BANK GUIDE — IEEE ISIMG NOOSPHERE

## 1. Location & Format
Questions live in `Assets/StreamingAssets/QuestionBank/` (and in the built game under `IEEE_NOOSPHERE_Data/StreamingAssets/QuestionBank/`):
- `questions_cis.json` (8+ questions)
- `questions_cs.json` (8+ questions)
- `questions_ras.json` (8+ questions)
- `questions_ias.json` (8+ questions)
- `questions_wie.json` (8+ questions)
- `questions_sight.json` (8+ questions)
- `questions_isimg_sb.json` (6+ questions)

## 2. JSON Schema
```json
{
  "communityId": "CIS",
  "communityTitle": "Computational Intelligence Society",
  "categoryType": "Technical Chapter",
  "questions": [
    {
      "id": "CIS_01",
      "communityId": "CIS",
      "questionText": "What is the main goal of machine learning?",
      "options": [
        "Enabling systems to learn patterns from data without explicit step-by-step rules",
        "Replacing all computer hardware with mechanical gears",
        "Storing files only in plain text format",
        "Disconnecting devices from all networks"
      ],
      "correctAnswerIndex": 0,
      "explanation": "Machine learning allows algorithms to identify patterns in data and improve performance on tasks automatically.",
      "difficulty": "Beginner",
      "hint": "Think about how computers can learn from examples and data.",
      "visualReference": "NeuralNetworkHologram",
      "sourceNote": "General computer science / computational intelligence definition",
      "validationStatus": "Verified"
    }
  ]
}
```

## 3. Editing Rules
1. Keep `correctAnswerIndex` between `0` and `3`.
2. Keep `questionText` concise (1–2 lines) for exhibition screen readability.
3. Always fill `explanation` so visitors learn even after a wrong guess.
4. Set `validationStatus` to `"Verified"` for general technical/IEEE facts or `"Needs validation"` for local Student Branch fields awaiting IEEE ISIMG SB confirmation.
5. No C# edits or Unity rebuild are required when editing JSON files in `StreamingAssets/QuestionBank/`.
