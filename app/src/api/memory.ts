
import { AuthUser } from '@/types/user.type';
import AsyncStorage from '@react-native-async-storage/async-storage';
import * as SecureStore from 'expo-secure-store';
import { toastErrorMessage } from '../utils/toastUtils';

type StoredPairs = {
    'google_idToken' : string;
    'google_user': AuthUser;
    'challengeId': string;
    'userId': string;
}

type StoredKey = keyof StoredPairs;
type StoredValue<TKey extends StoredKey> = StoredPairs[TKey];

const Memory = createMemory();
export default Memory;

function createMemory(){
    const prefix = "bty_";
    const secureKey = "google_idToken" as const;

    const storageKey = (key: StoredKey) => prefix + key;

    const set = async <TKey extends StoredKey>(key: TKey, value: StoredValue<TKey>): Promise<void> => {
        try {
            if (key === secureKey && typeof value === 'string') {
                await SecureStore.setItemAsync(storageKey(key), value);
                await AsyncStorage.removeItem(storageKey(key));
                return;
            }

            await AsyncStorage.setItem(storageKey(key), JSON.stringify(value));
        } catch (e) {
            toastErrorMessage(`Erro ao salvar a chave '${key}': ${e}`);
        }
    };

    const get = async <TKey extends StoredKey>(key: TKey): Promise<StoredValue<TKey> | null> => {
        try {
            if (key === secureKey)
                return await readToken() as StoredValue<TKey> | null;

            const jsonValue = await AsyncStorage.getItem(storageKey(key));
            return jsonValue === null
                ? null
                : (JSON.parse(jsonValue) satisfies StoredValue<TKey>);
        } catch (e) {
            toastErrorMessage(`Erro ao recuperar a chave '${key}' do AsyncStorage: ${e}`);
            return null;
        }
    }

    const readToken = async (): Promise<string | null> => {
        const secureValue = await SecureStore.getItemAsync(storageKey(secureKey));
        if (secureValue !== null)
            return secureValue;

        const legacyValue = await AsyncStorage.getItem(storageKey(secureKey));
        if (legacyValue === null)
            return null;

        const parsed: unknown = JSON.parse(legacyValue);
        if (typeof parsed !== 'string')
            return null;

        await SecureStore.setItemAsync(storageKey(secureKey), parsed);
        await AsyncStorage.removeItem(storageKey(secureKey));
        return parsed;
    };

    const remove = async <TKey extends StoredKey>(key: TKey): Promise<void> => {
        try {
            if (key === secureKey)
                await SecureStore.deleteItemAsync(storageKey(key));

            await AsyncStorage.removeItem(storageKey(key));
        } catch (e) {
            toastErrorMessage(`Erro ao remover a chave '${key}' do AsyncStorage: ${e}`);
        }
    }

    return {
        set,
        get,
        remove,
    }
}
