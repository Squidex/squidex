import { marked, Renderer } from 'marked';
class R extends Renderer { link({ href, tokens }) { return `<a href="${href}">${this.parser.parseInline(tokens)}</a>`; } }
const r = new R();
const esc = s => s.replace(/[<>"']|&(?!(#\d{1,7}|#[Xx][a-fA-F0-9]{1,6}|\w+);)/g, c => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', '\'': '&#39;' })[c]);
for (const s of ['[x](a\\"b)', 'www.x.com/"onmouseover=1', 'http://x.com/"y', '[x](a%22b)', '[x](a\\&quot;b)', '<http://a"b>']) {
    console.log(marked(s, { renderer: r }), ' || ', marked(esc(s), { renderer: r }));
}
