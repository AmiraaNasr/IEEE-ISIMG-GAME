# TEST PLAN — IEEE ISIMG NOOSPHERE

## 1. Automated Tests (Unity Test Framework)
1. **QuestionDatabaseTests**: Verifies all 7 JSON banks load (`CIS`, `CS`, `RAS`, `IAS`, `WIE`, `SIGHT`, `ISIMG_SB`), each community has >= 8 questions, `ISIMG_SB` has >= 5 questions including `"23 December 2023"`, all `correctAnswerIndex` values are in `[0,3]`, and non-repeating draw works.
2. **OrganizationFactsTests**: Verifies CIS/CS/RAS/IAS are classified as `Technical Chapter` and WIE/SIGHT are classified as `Affinity Group`, and founding date equals `23 December 2023`.
3. **ProgressionAndScoreTests**: Verifies score calculation, first-try bonus, node activation, badge unlocking for all 7 badges, and Finale trigger at 6/6 communities.
4. **LocalizationTests**: Verifies all required UI keys exist in `en.json`.
5. **ExhibitionResetTests**: Verifies session reset clears transient score/progress while preserving saved quality/audio settings.

## 2. Functional & Build Verification Checklist
- [ ] Unity project compiles with 0 compiler errors
- [ ] Main scene (`NoosphereMain.unity`) validates all references and official logos
- [ ] Windows Standalone x64 builds cleanly to `Builds/Windows/`
- [ ] Executable launches offline at 1920x1080 without crash
- [ ] Attract screen displays official IEEE ISIMG SB logo and responds to input
- [ ] Third-person movement, sprint, camera orbit, collision avoidance, and `V` 1st-person toggle verified
- [ ] All 6 destinations + Welcome Pavilion reachable and interactive
- [ ] Complete visitor journey tested through Finale activation and Results screen
- [ ] Pause, Map, Settings (Low/Medium/High), and Inactivity Reset verified
