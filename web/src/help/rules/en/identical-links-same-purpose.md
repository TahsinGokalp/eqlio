---
title: Make links with the same name go to the same place
criteria: 2.4.9
---

## What it means

The page has several links with the same accessible name that lead to different places, or links with the same name whose purpose differs. Level AAA asks that the purpose of each link can be told from the link text alone, without its surrounding sentence, paragraph or list item.

Many screen reader users move through a page by listing all of its links. In that list "Read more", "Details" or "Click here" appear several times without context, and people cannot tell which one they need.

The automated check compares links that share a name and asks a person to review those that lead to different addresses. Whether two addresses are really the same resource, and whether a name describes its link well enough, needs a person to judge.

This is a level AAA criterion. WCAG does not recommend requiring AAA as a general policy for entire sites, and findings of this rule do not change the score.

## Who it affects

- Screen reader users who navigate with a list of links or jump from link to link.
- People using voice control, who say the link text to follow a link.
- People with cognitive disabilities, who benefit from link text that is clear on its own.

## How to fix it

1. Write link text that says where the link goes or what it does, for example "Read more about our return policy".
2. If the visible text must stay short, add the missing words to the link itself, for example with visually hidden text inside the link.
3. Give links that lead to the same place the same name, and links that lead to different places different names.
4. Avoid generic names such as "Click here", "More" and "Details" on their own.

## Examples

```html incorrect
<h2>Returns</h2>
<p>You can return items within 30 days. <a href="/returns">Read more</a></p>
<h2>Delivery</h2>
<p>We deliver in two working days. <a href="/delivery">Read more</a></p>
```

```html correct
<h2>Returns</h2>
<p>You can return items within 30 days. <a href="/returns">Read more about returns</a></p>
<h2>Delivery</h2>
<p>We deliver in two working days. <a href="/delivery">Read more about delivery</a></p>
```
