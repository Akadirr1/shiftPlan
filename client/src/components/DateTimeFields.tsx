import { View } from 'react-native';

import { TextField } from './ui';

export interface DateTimeValue {
  date: string;
  time: string;
}

// Tarih ve saat düz metin olarak girilir (21.12.2026 ve 08:00). Böylece web ve telefonda
// aynı alan çalışır, ek tarih seçici paketi gerekmez.
export function DateTimeFields({
  label,
  value,
  onChange,
  error,
}: {
  label: string;
  value: DateTimeValue;
  onChange: (value: DateTimeValue) => void;
  error?: string | null;
}) {
  return (
    <View className="flex-row flex-wrap gap-3">
      <View className="min-w-[150px] flex-1">
        <TextField
          label={`${label} tarihi`}
          value={value.date}
          onChangeText={(date) => onChange({ ...value, date })}
          placeholder="GG.AA.YYYY"
          keyboardType="numbers-and-punctuation"
          error={error}
          maxLength={10}
        />
      </View>
      <View className="min-w-[110px] flex-1">
        <TextField
          label={`${label} saati`}
          value={value.time}
          onChangeText={(time) => onChange({ ...value, time })}
          placeholder="SS:DD"
          keyboardType="numbers-and-punctuation"
          maxLength={5}
        />
      </View>
    </View>
  );
}
