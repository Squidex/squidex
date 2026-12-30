import { marked, Renderer } from 'marked';
const ESC = /[<>"']|&(?!(#\d{1,7}|#[Xx][a-fA-F0-9]{1,6}|\w+);)/g;
const R = { '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' };
const esc = s => s.replace(ESC, c => R[c]);
class C extends Renderer {
    link({ href, tokens }) { const t = this.parser.parseInline(tokens); return `<a href="${href}" target="_blank">${t}</a>`; }
    code({ text }) { return `<pre>${text}</pre>`; }
}
const r = new C();
const inputs = [
    '[a](http://x"onmouseover=alert(1)//)',
    '[a](http://x&quot;onmouseover=alert(1))',
    '[a](http://x&#34;onmouseover=alert(1))',
    '[a](http://x\\"onmouseover=alert(1))',
    'http://x.com/"onmouseover=alert(1)',
    '![a](x"onerror=alert(1))',
    '![a](x&#34;onerror=alert(1))',
    '```\n&lt;img src=x onerror=alert(1)&gt;\n```',
    '`&#60;img&#62;`',
    '[a][r]\n\n[r]: http://x&#34;onmouseover=x',
];
for (const s of inputs) {
    console.log(s, '=>', marked(esc(s), { renderer: r }));
}
