export function createAttachmentSubmit(request) {
  let uploaded;

  return async function submitWithAttachment(softwareId, file, save) {
    if (!file) {
      uploaded = undefined;
      return save([]);
    }

    if (uploaded?.file !== file || uploaded.softwareId !== softwareId) {
      const query = new URLSearchParams({ softwareId, fileName: file.name });
      const reference = await request('/attachments?' + query, { method: 'POST', file });
      uploaded = { file, softwareId, reference };
    }

    try {
      const result = await save([uploaded.reference]);
      uploaded = undefined;
      return result;
    } catch (error) {
      // A rejected reference must be uploaded again. Keep it for retries of transient errors.
      if (error.status === 400) uploaded = undefined;
      throw error;
    }
  };
}
