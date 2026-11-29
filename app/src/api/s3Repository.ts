
import { refreshGoogleIdToken } from '@/src/api/googleSession';
import Memory from '@/src/api/memory';
import { shouldRetryWithFreshToken } from '@/src/utils/authRetry';
import { API_URL } from '@/src/utils/constants';
import * as FileSystem from 'expo-file-system/legacy';

const MAX_PHOTO_BYTES = 5 * 1024 * 1024;
const PHOTO_TOO_LARGE_MESSAGE = 'Essa foto passou de 5 MB. Tira outra ou escolhe uma mais leve';
const UPLOAD_FAILED_MESSAGE = 'A foto não subiu dessa vez. Tenta de novo';
const PHOTO_FIELD_NAME = 'photo';

const mimeTypeByExtension: Record<string, string> = {
    jpg: 'image/jpeg',
    jpeg: 'image/jpeg',
    png: 'image/png',
    webp: 'image/webp',
    heic: 'image/heic',
    heif: 'image/heic',
};

type UploadFileProps = {
    filePath: string;
}

type UploadResponseBody = {
    data?: { fileUrl?: string };
    reason?: string;
}

function toFileUri(filePath: string): string {
    return filePath.startsWith('file://') ? filePath : `file://${filePath}`;
}

function guessMimeType(fileUri: string): string {
    const extension = fileUri.split('?')[0].split('.').pop()?.toLowerCase() ?? '';
    return mimeTypeByExtension[extension] ?? 'image/jpeg';
}

async function ensureWithinSizeLimit(fileUri: string): Promise<void> {
    const info = await FileSystem.getInfoAsync(fileUri);
    if (info.exists && info.size > MAX_PHOTO_BYTES)
        throw new Error(PHOTO_TOO_LARGE_MESSAGE);
}

function postPhoto(fileUri: string, token: string | null) {
    return FileSystem.uploadAsync(`${API_URL}/Uploads`, fileUri, {
        httpMethod: 'POST',
        uploadType: FileSystem.FileSystemUploadType.MULTIPART,
        fieldName: PHOTO_FIELD_NAME,
        mimeType: guessMimeType(fileUri),
        headers: token ? { Authorization: `Bearer ${token}` } : {},
    });
}

function parseBody(body: string): UploadResponseBody {
    try {
        const parsed: unknown = JSON.parse(body);
        return typeof parsed === 'object' && parsed !== null ? parsed as UploadResponseBody : {};
    } catch {
        return {};
    }
}

function readFileUrl(status: number, body: string): string {
    const parsed = parseBody(body);

    if (status >= 200 && status < 300 && parsed.data?.fileUrl)
        return parsed.data.fileUrl;

    if (status === 413)
        throw new Error(PHOTO_TOO_LARGE_MESSAGE);

    console.error('Photo upload failed:', status, body);
    throw new Error(parsed.reason || UPLOAD_FAILED_MESSAGE);
}

export default function createS3Repository() {
    const uploadFile = async (props: UploadFileProps): Promise<string> => {
        const fileUri = toFileUri(props.filePath);
        await ensureWithinSizeLimit(fileUri);

        let result = await postPhoto(fileUri, await Memory.get('google_idToken'));

        if (shouldRetryWithFreshToken(result.status, false)) {
            const freshToken = await refreshGoogleIdToken();
            if (freshToken)
                result = await postPhoto(fileUri, freshToken);
        }

        return readFileUrl(result.status, result.body);
    };

    return {
        uploadFile,
    }
}
