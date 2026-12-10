# Unity project context — Trilha 2

<!-- unity-onboarding:generated:start -->
- Projeto: Petble/Shibbi reutilizado para a atividade independente da residência; branch exclusiva `release/trilha-2`.
- Unity: `6000.6.3f1`.
- Renderização: URP `17.6.0`.
- UI/entrada: uGUI `2.6.0`, Input System `1.20.0`; a barra é um `UnityEngine.UI.Image` apresentado por `RestInterfaceView`.
- Código: MonoBehaviours com referências serializadas e eventos simples; `ProgressionController` publica `Awarded`/`Reset`.
- Cena principal: `Assets/Scenes/SampleScene.unity`.
- Validação: Unity Test Framework `1.8.0` e Unity Pipeline `1.0.1` estão listados; nenhum Editor conectado no início desta implementação.
- Integração desta tarefa: `RestInterfaceView` continua dono do estado visual da barra; `Trilha2AchievementAnimation` anima o mesmo `Image`; `Trilha2AchievementAssetBuilder` fatia a arte e gera o clip/controller.
<!-- unity-onboarding:generated:end -->
