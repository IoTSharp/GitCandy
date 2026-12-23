const languages = document.querySelector('.access details');
document.addEventListener('click', event => {
  if (!languages.contains(event.target)) languages.open = false;
});
document.addEventListener('keydown', event => {
  if (event.key === 'Escape' && languages.open) {
    languages.open = false;
    languages.querySelector('summary').focus();
  }
});

const copy = document.querySelector('.shell button');
const commands = document.querySelector('.shell code');
if (navigator.clipboard?.writeText) {
  copy.hidden = false;
  copy.addEventListener('click', async () => {
    try {
      await navigator.clipboard.writeText(commands.textContent);
      copy.textContent = copy.dataset.copied;
    } catch {
      const selection = window.getSelection();
      selection.selectAllChildren(commands);
    }
  });
}
