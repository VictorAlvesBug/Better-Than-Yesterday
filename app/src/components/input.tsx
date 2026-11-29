import { getColor } from '@/types/color.type';
import React, { RefObject } from 'react';
import {
  TextInput,
  View
} from 'react-native';
import { twMerge } from 'tailwind-merge';
import { formatCpf, formatPhoneNumber } from '../utils/numberUtils';
import Icon from './icon';

type InputType = 'email' | 'nickname' | 'pix-key' | 'phone-number' | 'cpf' | 'default';

type IconPosition = 'top' | 'right' | 'bottom' | 'left';

type IconProps = React.ComponentProps<typeof Icon> & {
  position?: IconPosition;
  action?: () => void;
};

type InputProps = {
  placeholder?: string;
  value?: string | null;
  onChange?: (value: string) => void;
  className?: string;
  ref?: RefObject<TextInput | null>;
  typeable?: boolean;
  grayBackground?: boolean;
  inputType?: InputType;
  maxLength?: number;
  icon?: IconProps;
};

export default function Input({
  placeholder = '',
  value,
  onChange = () => {},
  className,
  ref,
  icon,
  inputType = 'default',
  typeable = true,
  grayBackground = false,
  maxLength,
}: InputProps) {

  const {
  position = 'left',
  } = icon ?? {};

  return (
    <View
      style={{
        borderColor: getColor("gray-b"),
        backgroundColor: getColor(grayBackground ? "gray-b" : "white"), 
        pointerEvents: typeable ? 'auto' : 'none'
      }}
      className={
        twMerge(
          'flex items-center justify-center gap-2 w-full px-3 bg-white border rounded-lg',
          getOrientationClass(position),
          className
        )
      }>
      <TextInput
          ref={ref}
          className="flex-1 outline-none"
          placeholder={placeholder}
          placeholderTextColor={getColor("gray-9")}
          value={value || ""}
          multiline={false}
          onChangeText={onChange}
          maxLength={maxLength}
          {...getKeyboardTypeProps(inputType, onChange)}
        />
      {
        icon && <Icon {...icon} onPress={icon.action} />
      }
    </View>
  );
}

function getOrientationClass(iconPosition: IconPosition) {
  switch (iconPosition) {
    case 'top':
      return 'flex-col-reverse';

    case 'right':
      return 'flex-row';

    case 'bottom':
      return 'flex-col';

    case 'left':
    default:
      return 'flex-row-reverse';
  }
}

function getKeyboardTypeProps(
  inputType: InputType,
  onChange: InputProps['onChange'] = () => {}): React.ComponentProps<typeof TextInput> {
  switch (inputType) {
    case 'email':
      return {
        onChangeText: (text) => onChange(text.replace(/[^a-zA-Z0-9@._%+\-]/g, '')),
        keyboardType: 'email-address',
        autoComplete: 'email',
        textContentType: 'emailAddress'
      };

    case 'nickname':
      return {
        keyboardType: 'default',
        autoComplete: 'nickname',
        textContentType: 'nickname'
      };

    case 'pix-key':
      return {
        onChangeText: (text) => onChange(text.replace(/[^A-Za-z0-9\-\.\/@_+]/g, '')),
        keyboardType: 'default',
      };

    case 'phone-number':
      return {
        onChangeText: (text) => onChange(formatPhoneNumber(text)),
        keyboardType: 'phone-pad',
        autoComplete: 'tel',
        textContentType: 'telephoneNumber',
        maxLength: 15
      };

    case 'cpf':
      return {
        onChangeText: (text) => onChange(formatCpf(text)),
        keyboardType: 'number-pad',
        maxLength: 14
      };

    case 'default':
    default:
      return {
        keyboardType: 'default'
      };
  }
}