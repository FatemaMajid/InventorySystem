

export default function SelectField({label,value,onChange,options,disabled=false}) {
    return <label>
        {label}
        <select disabled={disabled} value={value} onChange={e=>onChange(e.target.value)}>
            {options.map(([v,l])=><option key={v} value={v}>
                {l}
            </option>)}
        </select>
    </label>;
}
