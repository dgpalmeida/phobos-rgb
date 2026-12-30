# Publicação do Windows

Use MAJOR.MINOR.PATCH em `src/Phobos.csproj`. A interface e o instalador derivam a versão desse arquivo. O formato JSON dos perfis tem versão independente.

1. Para uma correção, aumente PATCH. Para recursos compatíveis, aumente MINOR. Para incompatibilidades, aumente MAJOR e documente a migração. Atualize o CHANGELOG e substitua as notas em `docs/release.md`.
2. Execute os testes do README, confira o modo bandeja e verifique os dois idiomas. Revise os arquivos preparados para evitar dados de pesquisa ou perfis pessoais.
3. Envie o commit à main e confirme os testes. Crie uma tag anotada idêntica à versão com prefixo v, por exemplo `git tag -a v0.6.1 -m "Phobos RGB 0.6.1"`. Publique com `git push origin v0.6.1`.
4. A partir da versão 0.6.1, o fluxo Windows valida a tag, publica o aplicativo autocontido, baixa o compilador portátil verificado, gera o instalador, instala e desinstala em uma máquina temporária e cria a release com a soma SHA-256. A 0.6.0 foi empacotada e verificada localmente.
5. Confira o download público e a soma. Preserve o AppId e o nome do instalador. Nunca substitua uma versão publicada por outro binário. Publique uma correção.

O script `packaging/icon.ps1` regenera o ICO em nove tamanhos no Windows. A licença do programa é PolyForm Noncommercial. A distribuição ainda não tem certificado de assinatura de código.
