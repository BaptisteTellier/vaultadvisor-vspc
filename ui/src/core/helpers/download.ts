/** Saves a file that the service answered in Base64. The helper of the portal writes text only. */
export const downloadBase64 = (fileName: string, contentType: string, content: string): void => {
    const bytes = Uint8Array.from(atob(content), character => character.charCodeAt(0));
    const url = URL.createObjectURL(new Blob([bytes], { type: contentType }));
    const link = document.createElement('a');
    link.href = url;
    link.download = fileName;
    document.body.appendChild(link);
    link.click();
    link.remove();
    // The browser reads the address after the click.
    setTimeout(() => URL.revokeObjectURL(url), 10_000);
};
