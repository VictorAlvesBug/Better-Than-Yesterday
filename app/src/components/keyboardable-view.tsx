import React from 'react';
import { KeyboardAwareScrollView } from 'react-native-keyboard-aware-scroll-view';
import { twMerge } from 'tailwind-merge';

type KeyboardableViewProps = {
    children: React.ReactNode;
    className?: string;
}

export default function KeyboardableView({ children, className }: KeyboardableViewProps) {
    return (
        <KeyboardAwareScrollView
            className={twMerge("flex-1", className)}
            style={{ flex: 1 }}
            enableOnAndroid
            keyboardShouldPersistTaps='handled'
        >
            {children}
        </KeyboardAwareScrollView>
    )
}
