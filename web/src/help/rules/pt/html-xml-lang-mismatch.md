---
title: Fazer com que lang e xml:lang indiquem o mesmo idioma
criteria: 3.1.1
---

## O que significa

O elemento `<html>` tem um atributo `lang` e um atributo `xml:lang`, e estes indicam idiomas base diferentes, por exemplo `lang="en"` e `xml:lang="fr"`. O atributo `xml:lang` é um resto do XHTML. Algumas ferramentas leem um atributo e outras leem o outro, pelo que uma discrepância faz com que programas diferentes tratem a página como estando em idiomas diferentes.

Para um leitor de ecrã, isso pode significar que a página é lida com a voz e a pronúncia erradas. Para uma ferramenta de tradução ou um motor de pesquisa, pode significar que se assume o idioma de origem errado. O problema é a própria contradição: não há forma fiável de saber qual dos valores prevalece.

A verificação compara apenas as subetiquetas do idioma principal. `lang="en-US"` com `xml:lang="en-GB"` não é assinalado, porque ambos são inglês. Uma pessoa continua a ter de confirmar que o idioma acordado é aquele em que a página está escrita.

## Quem é afetado

- Os utilizadores de leitores de ecrã, que podem ouvir o texto com as regras de outro idioma.
- As pessoas que utilizam síntese de voz ou ferramentas de leitura em voz alta.
- Os utilizadores de linhas braille, já que a saída em braille depende do idioma.
- As pessoas que dependem da tradução automática.

## Como corrigir

1. Decida em que idioma a página está realmente escrita.
2. Defina os dois atributos com esse idioma, ou simplesmente remova `xml:lang`. As páginas servidas como HTML normal não precisam dele.
3. Se a página for servida como XHTML (`application/xhtml+xml`), mantenha os dois atributos e dê-lhes o mesmo valor.
4. Descubra de onde vêm os dois valores. Muitas vezes, um está fixo num modelo enquanto o outro segue a definição de idioma do site; faça com que ambos sigam a mesma definição.
5. Verifique outros elementos da página que tenham os dois atributos, já que a mesma discrepância pode aparecer neles.

## Exemplos

```html incorrect
<html lang="en" xml:lang="fr">
```

```html correct
<html lang="en" xml:lang="en">
```
