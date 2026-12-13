export const EMAIL_REGEX = /^[^\s@]+@[^\s@]+\.[^\s@]+$/;

export function validatePhoneDigits(value) {
  if (!value) return 'Phone number is required.';
  const digits = value.replace(/\D/g, '');
  if (digits.length < 7 || digits.length > 15) {
    return 'Phone number must contain 7 to 15 digits.';
  }
  return true;
}

export function validateDob(value) {
  if (!value) return 'Date of birth is required.';
  const dob = new Date(`${value}T00:00:00`);
  const today = new Date();
  today.setHours(0, 0, 0, 0);

  if (Number.isNaN(dob.getTime())) {
    return 'Please enter a valid date of birth.';
  }
  if (dob > today) {
    return 'Date of birth cannot be in the future.';
  }
  const minDate = new Date(today);
  minDate.setFullYear(minDate.getFullYear() - 150);
  if (dob < minDate) {
    return 'Date of birth cannot be more than 150 years ago.';
  }
  return true;
}

export const BLOOD_GROUPS = ['A+', 'A-', 'B+', 'B-', 'AB+', 'AB-', 'O+', 'O-'];
export const GENDERS = ['Male', 'Female', 'Other'];
