---
title: Fornecer legendas para os vídeos
criteria: 1.2.2
---

## O que significa

Um elemento `<video>` não tem nenhum elemento `<track>` com `kind="captions"`. Se o vídeo tiver fala ou sons importantes, as pessoas que não conseguem ouvir o áudio não têm forma de o acompanhar.

As legendas mostram as palavras faladas como texto, sincronizadas com o vídeo, e indicam também os sons que importam, como música, risos ou uma campainha. As legendas que apenas traduzem o diálogo não são a mesma coisa, porque partem do princípio de que o espetador ouve os outros sons.

## Quem é afetado

- As pessoas surdas e com dificuldades auditivas.
- As pessoas que veem sem som, por exemplo numa biblioteca, nos transportes públicos ou com um altifalante avariado.
- As pessoas que não dominam o idioma falado, ou que compreendem melhor a ler.
- As pessoas com algumas incapacidades cognitivas ou de atenção, que beneficiam de ver e ouvir as palavras.

## Como corrigir

1. Crie um ficheiro de legendas, normalmente no formato WebVTT, que abranja toda a fala, as mudanças de interlocutor e os sons importantes.
2. Adicione-o ao vídeo com `<track kind="captions" src="…" srclang="…" label="…">`. Adicione `default` se as legendas tiverem de estar ativas desde o início.
3. Compare as legendas com o áudio: as legendas automáticas contêm muitas vezes erros e precisam de ser editadas.
4. Se o vídeo não tiver áudio, ou não tiver som com significado, as legendas não são necessárias; marque-o como sem som ou indique que não tem som.
5. Se o vídeo for, ele próprio, uma alternativa multimédia a um texto que já está na página, e estiver claramente identificado como tal, as legendas não são exigidas.

A verificação procura apenas uma faixa de legendas. Não consegue saber se as legendas são exatas, completas ou sincronizadas, e não vê as legendas gravadas na imagem. Uma pessoa tem de as rever.

## Exemplos

```html incorrect
<video controls src="/media/product-tour.mp4"></video>
```

```html correct
<video controls src="/media/product-tour.mp4">
  <track kind="captions" src="/media/product-tour.pt.vtt" srclang="pt" label="Português" default>
</video>
```
